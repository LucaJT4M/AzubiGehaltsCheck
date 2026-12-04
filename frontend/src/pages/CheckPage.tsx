import {
  useEffect,
  useRef,
  useState,
  type ChangeEvent,
  type CSSProperties,
  type FormEvent,
  type ReactNode,
  type RefObject,
} from 'react'
import { Link } from 'react-router'
import { useAuth } from '../auth/UseAuth'
import {
  AlertIcon,
  BuildingIcon,
  CheckIcon,
  ExternalIcon,
  HomeIcon,
  PencilIcon,
  SchoolIcon,
  UserIcon,
} from '../components/Icons'
import { useCountUp } from '../hooks/useCountUp'
import type { Profile } from '../profile/profile'

// Alle Werte als Text, weil Eingabefelder immer Text liefern.
// Umgewandelt in Zahlen wird erst beim Absenden.
type CheckFormData = {
  birthYear: string
  trainingType: string
  grossSalary: string
  livesWithParents: string
  commuteKm: string
}

type FieldKey = keyof CheckFormData
type FormErrors = Partial<Record<FieldKey, string>>

// Zusätzliche Angaben, die nur aus dem gespeicherten Profil kommen
type ProfileExtras = {
  previousQualification: boolean
  isMarried: boolean
  childrenInHousehold: boolean
}

// So sieht eine passende Leistung in der Antwort von POST /api/check aus
type BenefitMatch = {
  id: number
  name: string
  description: string
  applicationUrl: string
  source: string
  validFrom: string
  validUntil: string | null
}

type Choice = { value: string; label: string; description: string; icon: ReactNode }

type Step =
  | { key: FieldKey; kind: 'number'; question: string; hint: string; unit: string;
      placeholder: string; inputMode: 'numeric' | 'decimal'; step: string }
  | { key: FieldKey; kind: 'choice'; question: string; hint?: string; choices: Choice[] }

const emptyForm: CheckFormData = {
  birthYear: '',
  trainingType: '',
  grossSalary: '',
  livesWithParents: '',
  commuteKm: '',
}

const noExtras: ProfileExtras = { previousQualification: false, isMarried: false, childrenInHousehold: false }

const steps: Step[] = [
  {
    key: 'birthYear',
    kind: 'number',
    question: 'In welchem Jahr bist du geboren?',
    hint: 'Nur das Jahr – kein genaues Datum.',
    unit: '',
    placeholder: 'z. B. 2006',
    inputMode: 'numeric',
    step: '1',
  },
  {
    key: 'trainingType',
    kind: 'choice',
    question: 'Welche Art von Ausbildung machst du?',
    choices: [
      { value: 'InCompany', label: 'Betrieblich oder dual', description: 'Im Betrieb und in der Berufsschule', icon: <BuildingIcon size={26} /> },
      { value: 'SchoolBased', label: 'Schulisch', description: 'Nur an einer Berufsfachschule', icon: <SchoolIcon size={26} /> },
    ],
  },
  {
    key: 'grossSalary',
    kind: 'number',
    question: 'Wie viel verdienst du im Monat?',
    hint: 'Brutto, also vor Abzügen. Steht in deinem Ausbildungsvertrag.',
    unit: '€',
    placeholder: 'z. B. 950',
    inputMode: 'decimal',
    step: '0.01',
  },
  {
    key: 'livesWithParents',
    kind: 'choice',
    question: 'Wohnst du bei deinen Eltern?',
    choices: [
      { value: 'yes', label: 'Ja', description: 'Ich wohne bei meinen Eltern', icon: <HomeIcon size={26} /> },
      { value: 'no', label: 'Nein', description: 'Ich wohne woanders', icon: <UserIcon size={26} /> },
    ],
  },
  {
    key: 'commuteKm',
    kind: 'number',
    question: 'Wie weit ist dein Weg zur Arbeit?',
    hint: 'Einfache Strecke von der Wohnung zum Betrieb. 0, wenn du keinen Arbeitsweg hast.',
    unit: 'km',
    placeholder: 'z. B. 12',
    inputMode: 'decimal',
    step: '0.1',
  },
]

const SUMMARY = steps.length
const currentYear = new Date().getFullYear()
const euro = new Intl.NumberFormat('de-DE', { style: 'currency', currency: 'EUR' })
const decimal = new Intl.NumberFormat('de-DE', { maximumFractionDigits: 1 })
const dateFormat = new Intl.DateTimeFormat('de-DE')

// Prüft ein einzelnes Feld; gibt eine Meldung zurück oder undefined
function validateField(key: FieldKey, value: string): string | undefined {
  switch (key) {
    case 'birthYear': {
      if (value === '') return 'Bitte gib dein Geburtsjahr an.'
      const year = Number(value)
      if (!Number.isInteger(year) || year < currentYear - 70 || year > currentYear - 14) {
        return `Bitte gib ein Jahr zwischen ${currentYear - 70} und ${currentYear - 14} an.`
      }
      return undefined
    }
    case 'trainingType':
      return value === '' ? 'Bitte wähle die Art deiner Ausbildung.' : undefined
    case 'grossSalary': {
      if (value === '') return 'Bitte gib deine Vergütung an.'
      const salary = Number(value)
      return salary < 0 || salary > 10000 ? 'Bitte gib einen Betrag zwischen 0 und 10.000 € an.' : undefined
    }
    case 'livesWithParents':
      return value === '' ? 'Bitte wähle Ja oder Nein.' : undefined
    case 'commuteKm': {
      if (value === '') return 'Bitte gib deinen Arbeitsweg an (0, wenn du keinen hast).'
      const km = Number(value)
      return km < 0 || km > 500 ? 'Bitte gib eine Strecke zwischen 0 und 500 km an.' : undefined
    }
  }
}

// Lesbarer Wert für die Zusammenfassung
function formatValue(key: FieldKey, value: string): string {
  switch (key) {
    case 'trainingType':
      return value === 'InCompany' ? 'Betrieblich oder dual' : 'Schulisch'
    case 'livesWithParents':
      return value === 'yes' ? 'Ja' : 'Nein'
    case 'grossSalary':
      return `${euro.format(Number(value))} im Monat`
    case 'commuteKm':
      return `${decimal.format(Number(value))} km`
    default:
      return value
  }
}

const summaryLabels: Record<FieldKey, string> = {
  birthYear: 'Geburtsjahr',
  trainingType: 'Ausbildung',
  grossSalary: 'Vergütung (brutto)',
  livesWithParents: 'Wohnt bei den Eltern',
  commuteKm: 'Arbeitsweg',
}

// Fragebogen für den Anspruch-Check: eine Frage pro Schritt, dann Zusammenfassung und Ergebnis
export function CheckPage() {
  const { user, isLoading: isAuthLoading, authFetch } = useAuth()

  const [formData, setFormData] = useState<CheckFormData>(emptyForm)
  const [extras, setExtras] = useState<ProfileExtras>(noExtras)
  const [errors, setErrors] = useState<FormErrors>({})
  const [step, setStep] = useState(0)
  const [direction, setDirection] = useState<'forward' | 'back'>('forward')
  const [usedProfile, setUsedProfile] = useState(false)

  const [results, setResults] = useState<BenefitMatch[] | null>(null) // null = noch nicht geprüft
  const [isChecking, setIsChecking] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const headingRef = useRef<HTMLHeadingElement>(null)
  const hasMounted = useRef(false)

  // Angemeldet → gespeicherte Angaben aus dem Profil vorausfüllen
  useEffect(() => {
    if (isAuthLoading || !user) return
    let cancelled = false

    async function prefill() {
      try {
        const response = await authFetch('/api/profile')
        if (!response.ok || cancelled) return
        const profile: Profile = await response.json()

        const fromProfile: CheckFormData = {
          birthYear: profile.yearBorn === null ? '' : String(profile.yearBorn),
          trainingType: profile.trainingType ?? '',
          grossSalary: profile.grossSalary === null ? '' : String(profile.grossSalary),
          livesWithParents: profile.livesWithParents === null ? '' : profile.livesWithParents ? 'yes' : 'no',
          commuteKm: profile.commuteKm === null ? '' : String(profile.commuteKm),
        }
        if (cancelled) return

        const hasAny = Object.values(fromProfile).some((value) => value !== '')
        if (!hasAny) return

        // Nur leere Felder füllen – schon Eingegebenes bleibt
        setFormData((previous) => {
          const merged = { ...previous }
          for (const key of Object.keys(merged) as FieldKey[]) {
            if (merged[key] === '') merged[key] = fromProfile[key]
          }
          return merged
        })
        setExtras({
          previousQualification: profile.previousQualification ?? false,
          isMarried: profile.isMarried ?? false,
          childrenInHousehold: profile.childrenInHousehold ?? false,
        })
        setUsedProfile(true)

        // Alles vorhanden → direkt zur Zusammenfassung
        if (Object.values(fromProfile).every((value) => value !== '')) {
          setStep((current) => (current === 0 ? SUMMARY : current))
        }
      } catch {
        // Ohne Profil geht es ganz normal weiter
      }
    }

    prefill()
    return () => {
      cancelled = true
    }
  }, [isAuthLoading, user, authFetch])

  // Nach jedem Schrittwechsel Fokus auf die neue Frage (für Tastatur und Screenreader)
  useEffect(() => {
    if (!hasMounted.current) {
      hasMounted.current = true
      return
    }
    // Zahlenfrage → direkt ins Eingabefeld, sonst auf die Überschrift
    const currentStep = steps[step]
    if (results === null && currentStep?.kind === 'number') {
      document.getElementById(currentStep.key)?.focus()
    } else {
      headingRef.current?.focus()
    }
  }, [step, results])

  function goTo(nextStep: number) {
    setDirection(nextStep < step ? 'back' : 'forward')
    setStep(nextStep)
  }

  function handleChange(event: ChangeEvent<HTMLInputElement>) {
    const { name, value } = event.target
    setFormData((previous) => ({ ...previous, [name]: value }))
    setErrors((previous) => ({ ...previous, [name]: undefined }))
  }

  async function runCheck() {
    // Sicherheitshalber alles noch einmal prüfen
    const firstInvalid = steps.findIndex((s) => validateField(s.key, formData[s.key]))
    if (firstInvalid !== -1) {
      const key = steps[firstInvalid].key
      setErrors({ [key]: validateField(key, formData[key]) })
      goTo(firstInvalid)
      return
    }

    setIsChecking(true)
    setError(null)
    try {
      const response = await fetch('/api/check', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          birthYear: Number(formData.birthYear),
          trainingType: formData.trainingType,
          grossSalary: Number(formData.grossSalary),
          livesWithParents: formData.livesWithParents === 'yes',
          commuteKm: Number(formData.commuteKm),
          ...extras,
        }),
        signal: AbortSignal.timeout(15_000),
      })
      if (!response.ok) throw new Error(`Serverfehler ${response.status}`)

      const data: BenefitMatch[] = await response.json()
      setResults(data)
      window.scrollTo({ top: 0 })
    } catch {
      setError('Die Prüfung hat nicht geklappt. Prüfe deine Internetverbindung und versuche es noch einmal.')
    } finally {
      setIsChecking(false)
    }
  }

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    if (step === SUMMARY) {
      void runCheck()
      return
    }

    const { key } = steps[step]
    const message = validateField(key, formData[key])
    if (message) {
      setErrors((previous) => ({ ...previous, [key]: message }))
      return
    }
    goTo(step + 1)
  }

  function restart() {
    setResults(null)
    setFormData(emptyForm)
    setExtras(noExtras)
    setUsedProfile(false)
    setErrors({})
    setError(null)
    goTo(0)
  }

  if (results !== null) {
    return (
      <section className="check-page">
        <ResultsView
          results={results}
          headingRef={headingRef}
          onEdit={() => {
            setResults(null)
            goTo(SUMMARY)
          }}
          onRestart={restart}
        />
      </section>
    )
  }

  // Schon bei Frage 1 ein Stück gefüllt – zeigt, dass es losgegangen ist
  const progress = Math.round(((Math.min(step, SUMMARY) + 1) / (SUMMARY + 1)) * 100)
  const current = step < SUMMARY ? steps[step] : null
  const fieldError = current ? errors[current.key] : undefined

  return (
    <section className="check-page">
      <div className="check-card">
        <div className="check-progress">
          <div className="check-progress-text" aria-live="polite">
            {current ? `Frage ${step + 1} von ${steps.length}` : 'Alles beantwortet'}
          </div>
          <div
            className="check-progress-track"
            role="progressbar"
            aria-label="Fortschritt"
            aria-valuemin={0}
            aria-valuemax={100}
            aria-valuenow={progress}
          >
            <div className="check-progress-bar" style={{ width: `${progress}%` }} />
          </div>
        </div>

        {usedProfile && (
          <p className="profile-note">
            <CheckIcon size={16} />
            Angaben aus deinem Profil übernommen – du kannst sie hier ändern.
          </p>
        )}

        <form onSubmit={handleSubmit} noValidate>
          {/* "key" sorgt dafür, dass die Einblende-Animation bei jedem Schritt neu startet */}
          <div key={step} className={`check-step check-step-${direction}`}>
            {current?.kind === 'number' && (
              <div className="form-field">
                <h1 id="question" className="check-question" tabIndex={-1} ref={headingRef}>
                  {current.question}
                </h1>
                <div className={current.unit ? 'input-unit' : undefined} data-unit={current.unit || undefined}>
                  <input
                    id={current.key}
                    name={current.key}
                    type="number"
                    inputMode={current.inputMode}
                    step={current.step}
                    min="0"
                    placeholder={current.placeholder}
                    autoComplete="off"
                    className="input-lg"
                    aria-labelledby="question"
                    aria-describedby={fieldError ? `${current.key}-error` : `${current.key}-hint`}
                    aria-invalid={fieldError ? true : undefined}
                    value={formData[current.key]}
                    onChange={handleChange}
                  />
                </div>
                {fieldError ? (
                  <span id={`${current.key}-error`} className="form-error">{fieldError}</span>
                ) : (
                  <span id={`${current.key}-hint`} className="form-hint">{current.hint}</span>
                )}
              </div>
            )}

            {current?.kind === 'choice' && (
              <fieldset
                className="choice-group"
                aria-labelledby="question"
                aria-describedby={fieldError ? `${current.key}-error` : undefined}
              >
                <h1 id="question" className="check-question" tabIndex={-1} ref={headingRef}>
                  {current.question}
                </h1>
                <div className="choice-grid">
                  {current.choices.map((choice) => {
                    const isChecked = formData[current.key] === choice.value
                    return (
                      <label key={choice.value} className={isChecked ? 'choice is-checked' : 'choice'}>
                        <input
                          type="radio"
                          className="choice-input"
                          name={current.key}
                          value={choice.value}
                          checked={isChecked}
                          onChange={handleChange}
                        />
                        <span className="choice-icon">{choice.icon}</span>
                        <span className="choice-text">
                          <strong>{choice.label}</strong>
                          <span>{choice.description}</span>
                        </span>
                        <span className="choice-mark" aria-hidden="true"><CheckIcon size={14} /></span>
                      </label>
                    )
                  })}
                </div>
                {fieldError && (
                  <span id={`${current.key}-error`} className="form-error">{fieldError}</span>
                )}
              </fieldset>
            )}

            {step === SUMMARY && (
              <div>
                <h1 className="check-question" tabIndex={-1} ref={headingRef}>Passt alles?</h1>
                <p className="check-subline">Prüfe kurz deine Angaben. Mit einem Klick kannst du jede ändern.</p>
                <dl className="summary">
                  {steps.map((s, index) => (
                    <div key={s.key} className="summary-row">
                      <dt>{summaryLabels[s.key]}</dt>
                      <dd>{formatValue(s.key, formData[s.key])}</dd>
                      <button
                        type="button"
                        className="summary-edit"
                        aria-label={`${summaryLabels[s.key]} ändern`}
                        onClick={() => goTo(index)}
                      >
                        <PencilIcon size={16} />
                      </button>
                    </div>
                  ))}
                </dl>
              </div>
            )}
          </div>

          {error && (
            <p className="alert alert-error" role="alert">
              <AlertIcon size={20} />
              {error}
            </p>
          )}

          <div className="check-actions">
            {step > 0 ? (
              <button type="button" className="btn btn-quiet" onClick={() => goTo(step - 1)}>
                Zurück
              </button>
            ) : (
              <span />
            )}
            <button type="submit" className="btn btn-primary btn-lg" disabled={isChecking}>
              {isChecking && <span className="spinner" aria-hidden="true" />}
              {step === SUMMARY ? (isChecking ? 'Wird geprüft…' : 'Jetzt prüfen') : 'Weiter'}
            </button>
          </div>
        </form>
      </div>

      {!isAuthLoading && (
        <p className="check-footnote">
          {user ? (
            <>Deine gespeicherten Angaben änderst du unter <Link to="/konto">Mein Konto</Link>.</>
          ) : (
            <>
              Wir speichern nichts, solange du nicht angemeldet bist. Mit einem{' '}
              <Link to="/login">Konto</Link> füllt sich der Check beim nächsten Mal von selbst aus.
            </>
          )}
        </p>
      )}
    </section>
  )
}

type ResultsViewProps = {
  results: BenefitMatch[]
  headingRef: RefObject<HTMLHeadingElement | null>
  onEdit: () => void
  onRestart: () => void
}

// Ergebnisanzeige: Zahl zählt hoch, Karten erscheinen nacheinander
function ResultsView({ results, headingRef, onEdit, onRestart }: ResultsViewProps) {
  const count = useCountUp(results.length, 600)
  const hasResults = results.length > 0

  return (
    <div className="results">
      <div className={hasResults ? 'results-hero' : 'results-hero results-hero-empty'}>
        {hasResults && <span className="results-count" aria-hidden="true">{count}</span>}
        <div>
          <h1 tabIndex={-1} ref={headingRef}>
            {hasResults
              ? `${results.length === 1 ? 'Eine Leistung könnte' : `${results.length} Leistungen könnten`} zu dir passen`
              : 'Keine passende Leistung gefunden'}
          </h1>
          <p>
            {hasResults
              ? 'Öffne den Antrag direkt bei der zuständigen Stelle. Dort wird geprüft, ob und wie viel du bekommst.'
              : 'Nach deinen Angaben passt aktuell keine der geprüften Leistungen. Ändern sich Gehalt, Wohnsituation oder Arbeitsweg, lohnt sich ein neuer Check.'}
          </p>
        </div>
      </div>

      {hasResults && (
        <ul className="result-cards">
          {results.map((benefit, index) => (
            <li key={benefit.id} className="result-card-item" style={{ '--i': index } as CSSProperties}>
              <div className="result-card-head">
                <span className="result-card-check" aria-hidden="true"><CheckIcon size={18} /></span>
                <h2>{benefit.name}</h2>
              </div>
              <p>{benefit.description}</p>
              <div className="result-card-actions">
                <a
                  href={benefit.applicationUrl}
                  target="_blank"
                  rel="noopener noreferrer"
                  className="btn btn-primary"
                >
                  Antrag öffnen
                  <ExternalIcon size={16} />
                  <span className="sr-only"> (öffnet in neuem Tab)</span>
                </a>
                <a href={benefit.source} target="_blank" rel="noopener noreferrer" className="text-link">
                  Quelle ansehen
                  <span className="sr-only"> (öffnet in neuem Tab)</span>
                </a>
              </div>
              <span className="result-card-meta">
                Regeln gültig ab {dateFormat.format(new Date(benefit.validFrom))}
              </span>
            </li>
          ))}
        </ul>
      )}

      <div className="results-actions">
        <button type="button" className="btn btn-secondary" onClick={onEdit}>Angaben ändern</button>
        <button type="button" className="btn btn-quiet" onClick={onRestart}>Neu starten</button>
      </div>

      <p className="check-footnote">Das Ergebnis ist eine Orientierung und keine Rechtsberatung.</p>
    </div>
  )
}
