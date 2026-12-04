import { useEffect, useState, type ChangeEvent, type FormEvent, type ReactNode } from 'react'
import { Link, useNavigate } from 'react-router'
import { useAuth } from '../auth/UseAuth'
import { AlertIcon, CheckIcon, DocumentIcon } from '../components/Icons'
import { PasswordInput } from '../components/PasswordInput'
import {
  emptyProfileForm,
  formToProfile,
  profileToForm,
  validateProfile,
  type ProfileErrors,
  type ProfileForm,
} from '../profile/profile'

type Status = { type: 'success' | 'error'; text: string } | null

const sections = [
  { id: 'profile', label: 'Meine Angaben' },
  { id: 'email', label: 'E-Mail-Adresse' },
  { id: 'password', label: 'Passwort' },
  { id: 'results', label: 'Ergebnisse' },
  { id: 'delete', label: 'Konto löschen' },
]

// Vorläufig ohne Funktion (E-Mail und Passwort) – wird später an die API angebunden
function preventSubmit(event: FormEvent<HTMLFormElement>) {
  event.preventDefault()
}

type SettingsCardProps = {
  id: string
  title: string
  description?: string
  danger?: boolean
  children: ReactNode
}

// Einheitlicher Rahmen für jeden Bereich der Seite
function SettingsCard({ id, title, description, danger = false, children }: SettingsCardProps) {
  return (
    <section
      id={id}
      className={danger ? 'settings-card settings-card-danger' : 'settings-card'}
      aria-labelledby={`${id}-title`}
    >
      <div className="settings-card-header">
        <h2 id={`${id}-title`}>{title}</h2>
        {description && <p>{description}</p>}
      </div>
      {children}
    </section>
  )
}

type SegmentedProps = {
  name: keyof ProfileForm
  label: string
  value: string
  options: { value: string; label: string }[]
  onChange: (event: ChangeEvent<HTMLInputElement>) => void
}

// Auswahl als Segment-Schalter; "Keine Angabe" ist immer die erste Option
function Segmented({ name, label, value, options, onChange }: SegmentedProps) {
  const allOptions = [{ value: '', label: 'Keine Angabe' }, ...options]
  return (
    <fieldset className="form-field segmented-field">
      <legend>{label}</legend>
      <div className="segmented">
        {allOptions.map((option) => (
          <label key={option.value} className={value === option.value ? 'segment is-active' : 'segment'}>
            <input
              type="radio"
              name={name}
              value={option.value}
              checked={value === option.value}
              onChange={onChange}
            />
            {option.label}
          </label>
        ))}
      </div>
    </fieldset>
  )
}

const yesNo = [
  { value: 'yes', label: 'Ja' },
  { value: 'no', label: 'Nein' },
]

type NumberFieldProps = {
  id: keyof ProfileForm
  label: string
  placeholder: string
  unit?: string
  inputMode: 'numeric' | 'decimal'
  value: string
  error?: string
  onChange: (event: ChangeEvent<HTMLInputElement>) => void
}

// Zahlenfeld mit optionaler Einheit und Fehlermeldung direkt darunter
function NumberField({ id, label, placeholder, unit, inputMode, value, error, onChange }: NumberFieldProps) {
  return (
    <div className="form-field">
      <label htmlFor={id}>{label}</label>
      <div className={unit ? 'input-unit' : undefined} data-unit={unit}>
        <input
          id={id}
          name={id}
          type="number"
          inputMode={inputMode}
          placeholder={placeholder}
          autoComplete="off"
          value={value}
          onChange={onChange}
          aria-invalid={error ? true : undefined}
          aria-describedby={error ? `${id}-error` : undefined}
        />
      </div>
      {error && <span id={`${id}-error`} className="form-error">{error}</span>}
    </div>
  )
}

function StatusMessage({ status }: { status: Status }) {
  if (!status) return null
  return (
    <p className={status.type === 'success' ? 'alert alert-success' : 'alert alert-error'} role="status">
      {status.type === 'success' ? <CheckIcon size={18} /> : <AlertIcon size={18} />}
      {status.text}
    </p>
  )
}

// Seite "Mein Konto": Profil, E-Mail, Passwort, Ergebnisse, Konto löschen
export function AccountPage() {
  const { user, authFetch, logout } = useAuth()
  const navigate = useNavigate()
  const email = user?.email ?? ''
  const initial = email.charAt(0).toUpperCase()

  const [profileForm, setProfileForm] = useState<ProfileForm>(emptyProfileForm)
  const [profileErrors, setProfileErrors] = useState<ProfileErrors>({})
  const [isProfileLoading, setIsProfileLoading] = useState(true)
  const [isSavingProfile, setIsSavingProfile] = useState(false)
  const [profileStatus, setProfileStatus] = useState<Status>(null)
  const [deleteError, setDeleteError] = useState<string | null>(null)

  // Gespeichertes Profil beim Öffnen laden (404 = noch nichts gespeichert)
  useEffect(() => {
    let cancelled = false

    async function loadProfile() {
      try {
        const response = await authFetch('/api/profile')
        if (response.ok && !cancelled) {
          setProfileForm(profileToForm(await response.json()))
        }
      } catch {
        if (!cancelled) {
          setProfileStatus({ type: 'error', text: 'Deine Angaben konnten nicht geladen werden.' })
        }
      } finally {
        if (!cancelled) setIsProfileLoading(false)
      }
    }

    loadProfile()
    return () => {
      cancelled = true
    }
  }, [authFetch])

  function handleProfileChange(event: ChangeEvent<HTMLInputElement | HTMLSelectElement>) {
    const { name, value } = event.target
    setProfileForm((previous) => ({ ...previous, [name]: value }))
    setProfileErrors((previous) => ({ ...previous, [name]: undefined }))
    setProfileStatus(null)
  }

  async function handleSaveProfile(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    // Zuerst ausgefüllte Felder prüfen
    const foundErrors = validateProfile(profileForm)
    setProfileErrors(foundErrors)
    const firstInvalid = Object.keys(foundErrors)[0]
    if (firstInvalid) {
      document.getElementById(firstInvalid)?.focus()
      return
    }

    setIsSavingProfile(true)
    setProfileStatus(null)
    try {
      const response = await authFetch('/api/profile', {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(formToProfile(profileForm)),
      })
      if (response.status === 400) {
        setProfileStatus({ type: 'error', text: 'Bitte prüfe deine Eingaben.' })
        return
      }
      if (!response.ok) throw new Error()
      setProfileStatus({ type: 'success', text: 'Gespeichert. Der Anspruch-Check füllt sich jetzt mit diesen Angaben aus.' })
    } catch {
      setProfileStatus({ type: 'error', text: 'Speichern hat nicht geklappt. Bitte versuche es später erneut.' })
    } finally {
      setIsSavingProfile(false)
    }
  }

  async function handleDeleteProfile() {
    if (!window.confirm('Möchtest du alle gespeicherten Angaben löschen?')) return

    setProfileStatus(null)
    try {
      const response = await authFetch('/api/profile', { method: 'DELETE' })
      if (!response.ok) throw new Error()
      setProfileForm(emptyProfileForm)
      setProfileErrors({})
      setProfileStatus({ type: 'success', text: 'Deine Angaben wurden gelöscht.' })
    } catch {
      setProfileStatus({ type: 'error', text: 'Löschen hat nicht geklappt. Bitte versuche es später erneut.' })
    }
  }

  async function handleDeleteAccount() {
    const confirmed = window.confirm(
      'Willst du dein Konto wirklich löschen? Alle gespeicherten Angaben und Ergebnisse gehen verloren.',
    )
    if (!confirmed) return

    setDeleteError(null)
    try {
      const response = await authFetch('/api/account', { method: 'DELETE' })
      if (!response.ok) throw new Error()
      await logout()
      navigate('/', { replace: true })
    } catch {
      setDeleteError('Das Konto konnte nicht gelöscht werden. Bitte versuche es später erneut.')
    }
  }

  return (
    <div className="account-page container">
      <header className="account-header">
        <span className="account-avatar" aria-hidden="true">{initial}</span>
        <div>
          <h1>Mein Konto</h1>
          <p>Angemeldet als <strong>{email}</strong></p>
        </div>
      </header>

      <div className="account-layout">
        <nav className="account-nav" aria-label="Bereiche im Konto">
          {sections.map((section) => (
            <a key={section.id} href={`#${section.id}`}>{section.label}</a>
          ))}
        </nav>

        <div className="account-content">
          <SettingsCard
            id="profile"
            title="Meine Angaben"
            description="Alles freiwillig. Was du hier speicherst, trägt der Anspruch-Check automatisch für dich ein."
          >
            {isProfileLoading ? (
              <div className="skeleton-grid" aria-label="Angaben werden geladen">
                {Array.from({ length: 4 }, (_, index) => <span key={index} className="skeleton" />)}
              </div>
            ) : (
              <form className="form-stack" onSubmit={handleSaveProfile} noValidate>
                <div className="form-grid">
                  <NumberField id="yearBorn" label="Geburtsjahr" placeholder="z. B. 2006" inputMode="numeric"
                    value={profileForm.yearBorn} error={profileErrors.yearBorn} onChange={handleProfileChange} />
                  <NumberField id="grossSalary" label="Vergütung pro Monat (brutto)" placeholder="z. B. 950"
                    unit="€" inputMode="decimal" value={profileForm.grossSalary} error={profileErrors.grossSalary}
                    onChange={handleProfileChange} />
                  <NumberField id="commuteKm" label="Arbeitsweg (einfache Strecke)" placeholder="z. B. 12"
                    unit="km" inputMode="decimal" value={profileForm.commuteKm} error={profileErrors.commuteKm}
                    onChange={handleProfileChange} />
                </div>

                <Segmented name="trainingType" label="Art der Ausbildung" value={profileForm.trainingType}
                  options={[{ value: 'InCompany', label: 'Betrieblich / dual' }, { value: 'SchoolBased', label: 'Schulisch' }]}
                  onChange={handleProfileChange} />
                <Segmented name="livesWithParents" label="Wohnst du bei deinen Eltern?"
                  value={profileForm.livesWithParents} options={yesNo} onChange={handleProfileChange} />
                <Segmented name="isMarried" label="Bist du verheiratet?"
                  value={profileForm.isMarried} options={yesNo} onChange={handleProfileChange} />
                <Segmented name="childrenInHousehold" label="Leben Kinder in deinem Haushalt?"
                  value={profileForm.childrenInHousehold} options={yesNo} onChange={handleProfileChange} />
                <Segmented name="previousQualification" label="Hast du schon eine Ausbildung abgeschlossen?"
                  value={profileForm.previousQualification} options={yesNo} onChange={handleProfileChange} />

                <StatusMessage status={profileStatus} />

                <div className="settings-actions">
                  <button type="button" className="btn btn-quiet" onClick={handleDeleteProfile}>
                    Angaben löschen
                  </button>
                  <button type="submit" className="btn btn-primary" disabled={isSavingProfile}>
                    {isSavingProfile && <span className="spinner" aria-hidden="true" />}
                    {isSavingProfile ? 'Wird gespeichert…' : 'Angaben speichern'}
                  </button>
                </div>
              </form>
            )}
          </SettingsCard>

          <SettingsCard id="email" title="E-Mail-Adresse ändern">
            <form className="form-stack" onSubmit={preventSubmit} noValidate>
              <div className="form-grid">
                <div className="form-field">
                  <label htmlFor="newEmail">Neue E-Mail-Adresse</label>
                  <input id="newEmail" name="newEmail" type="email" autoComplete="email" spellCheck={false} />
                </div>
                <div className="form-field">
                  <label htmlFor="emailPassword">Aktuelles Passwort</label>
                  <PasswordInput id="emailPassword" name="currentPassword" autoComplete="current-password" />
                </div>
              </div>
              <span className="form-hint">Zur Sicherheit bestätigst du die Änderung mit deinem Passwort.</span>
              <div className="settings-actions">
                <button type="submit" className="btn btn-primary">E-Mail ändern</button>
              </div>
            </form>
          </SettingsCard>

          <SettingsCard id="password" title="Passwort ändern">
            <form className="form-stack" onSubmit={preventSubmit} noValidate>
              {/* Für Passwort-Manager: zu welchem Konto das neue Passwort gehört */}
              <input type="email" name="username" autoComplete="username" value={email} readOnly hidden />
              <div className="form-field">
                <label htmlFor="currentPassword">Aktuelles Passwort</label>
                <PasswordInput id="currentPassword" name="currentPassword" autoComplete="current-password" />
              </div>
              <div className="form-grid">
                <div className="form-field">
                  <label htmlFor="newPassword">Neues Passwort</label>
                  <PasswordInput id="newPassword" name="newPassword" autoComplete="new-password"
                    aria-describedby="newPassword-hint" />
                </div>
                <div className="form-field">
                  <label htmlFor="newPasswordRepeat">Neues Passwort wiederholen</label>
                  <PasswordInput id="newPasswordRepeat" name="newPasswordRepeat" autoComplete="new-password" />
                </div>
              </div>
              <span id="newPassword-hint" className="form-hint">
                Mindestens 10 Zeichen mit Groß- und Kleinbuchstaben, Ziffer und Sonderzeichen.
              </span>
              <div className="settings-actions">
                <button type="submit" className="btn btn-primary">Passwort ändern</button>
              </div>
            </form>
          </SettingsCard>

          <SettingsCard id="results" title="Gespeicherte Ergebnisse">
            <div className="empty-state">
              <span className="empty-state-icon" aria-hidden="true"><DocumentIcon size={28} /></span>
              <p className="empty-state-title">Noch keine Ergebnisse gespeichert</p>
              <p>Nach einem Anspruch-Check kannst du dein Ergebnis hier ablegen.</p>
              <Link to="/check" className="btn btn-secondary">Anspruch prüfen</Link>
            </div>
          </SettingsCard>

          <SettingsCard
            id="delete"
            title="Konto löschen"
            description="Dein Konto und alle gespeicherten Daten (Angaben und Ergebnisse) werden endgültig gelöscht. Das lässt sich nicht rückgängig machen."
            danger
          >
            {deleteError && (
              <p className="alert alert-error" role="alert">
                <AlertIcon size={18} />
                {deleteError}
              </p>
            )}
            <div>
              <button type="button" className="btn btn-danger" onClick={handleDeleteAccount}>
                Konto endgültig löschen
              </button>
            </div>
          </SettingsCard>
        </div>
      </div>
    </div>
  )
}
