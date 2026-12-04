import { useCallback, useEffect, useId, useState, type ChangeEvent, type FormEvent, type ReactNode } from 'react'
import { useAuth } from '../auth/UseAuth'
import {
  allowedOperators,
  benefitToForm,
  defaultValue,
  describeRule,
  emptyBenefitForm,
  ruleFields,
  ruleOperators,
  trainingTypeLabels,
  validateBenefit,
  validateRuleValue,
  type AdminBenefit,
  type AdminRule,
  type BenefitForm,
  type BenefitFormErrors,
  type RuleField,
  type RuleOperator,
} from '../admin/rules'
import { AlertIcon, CheckIcon, DocumentIcon, ExternalIcon, PencilIcon } from '../components/Icons'

type Notice = { type: 'success' | 'error'; text: string } | null
type Filter = 'all' | 'active' | 'inactive'
type AuthFetch = (url: string, init?: RequestInit) => Promise<Response>

const BENEFIT_API = '/api/admin/AdminBenefit'
const RULE_API = '/api/admin/AdminRules'

const dateFormat = new Intl.DateTimeFormat('de-DE', { day: '2-digit', month: '2-digit', year: 'numeric' })

// "2026-01-01" ohne Zeitzonen-Verschiebung anzeigen
function formatDate(value: string): string {
  const [year, month, day] = value.split('-').map(Number)
  return dateFormat.format(new Date(year, month - 1, day))
}

// Fehlermeldung aus ProblemDetails lesen (auch Validierungsfehler mit "errors")
async function readProblem(response: Response, fallback: string): Promise<string> {
  try {
    const problem = await response.json()
    if (problem.errors) {
      const first = Object.values(problem.errors as Record<string, string[]>).flat()[0]
      if (first) return first
    }
    return problem.detail ?? problem.title ?? fallback
  } catch {
    return fallback
  }
}

function jsonRequest(method: string, body: unknown): RequestInit {
  return {
    method,
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
    signal: AbortSignal.timeout(15_000),
  }
}

function benefitPayload(id: number, form: BenefitForm) {
  return {
    id,
    name: form.name.trim(),
    description: form.description.trim(),
    applicationUrl: form.applicationUrl.trim(),
    source: form.source.trim(),
    validFrom: form.validFrom,
    validUntil: form.validUntil || null,
    isActive: form.isActive,
  }
}

function NoticeMessage({ notice }: { notice: Notice }) {
  if (!notice) return null
  return (
    <p className={notice.type === 'success' ? 'alert alert-success' : 'alert alert-error'}>
      {notice.type === 'success' ? <CheckIcon size={18} /> : <AlertIcon size={18} />}
      {notice.text}
    </p>
  )
}

type ConfirmButtonProps = {
  label: string
  question: string
  confirmLabel: string
  onConfirm: () => Promise<void> | void
  className?: string
}

// Zwei Schritte statt window.confirm: erst fragen, dann ausführen
function ConfirmButton({ label, question, confirmLabel, onConfirm, className = 'btn btn-quiet' }: ConfirmButtonProps) {
  const [isAsking, setIsAsking] = useState(false)
  const [isBusy, setIsBusy] = useState(false)

  async function handleConfirm() {
    setIsBusy(true)
    try {
      await onConfirm()
    } finally {
      setIsBusy(false)
      setIsAsking(false)
    }
  }

  if (!isAsking) {
    return (
      <button type="button" className={className} onClick={() => setIsAsking(true)}>
        {label}
      </button>
    )
  }

  return (
    <span className="confirm-inline" role="group" aria-label={question}>
      <span className="confirm-question">{question}</span>
      <button type="button" className="btn btn-danger btn-sm" onClick={handleConfirm} disabled={isBusy}>
        {isBusy && <span className="spinner" aria-hidden="true" />}
        {confirmLabel}
      </button>
      <button type="button" className="btn btn-quiet btn-sm" onClick={() => setIsAsking(false)} disabled={isBusy}>
        Abbrechen
      </button>
    </span>
  )
}

type TextFieldProps = {
  id: string
  label: string
  value: string
  error?: string
  type?: 'text' | 'url' | 'date'
  placeholder?: string
  hint?: string
  onChange: (event: ChangeEvent<HTMLInputElement>) => void
}

function TextField({ id, label, value, error, type = 'text', placeholder, hint, onChange }: TextFieldProps) {
  const describedBy = [error ? `${id}-error` : '', hint ? `${id}-hint` : ''].filter(Boolean).join(' ')
  return (
    <div className="form-field">
      <label htmlFor={id}>{label}</label>
      <input
        id={id}
        name={id.split('-').pop()}
        type={type}
        value={value}
        placeholder={placeholder}
        autoComplete="off"
        spellCheck={type === 'url' ? false : undefined}
        onChange={onChange}
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy || undefined}
      />
      {hint && <span id={`${id}-hint`} className="form-hint">{hint}</span>}
      {error && <span id={`${id}-error`} className="form-error">{error}</span>}
    </div>
  )
}

type BenefitEditorProps = {
  idPrefix: string
  initial: BenefitForm
  isNew: boolean
  submitLabel: string
  onSubmit: (form: BenefitForm) => Promise<string | null>
  onCancel: () => void
}

// Formular für eine Leistung – zum Anlegen und zum Bearbeiten
function BenefitEditor({ idPrefix, initial, isNew, submitLabel, onSubmit, onCancel }: BenefitEditorProps) {
  const [form, setForm] = useState<BenefitForm>(initial)
  const [errors, setErrors] = useState<BenefitFormErrors>({})
  const [serverError, setServerError] = useState<string | null>(null)
  const [isSaving, setIsSaving] = useState(false)

  function handleChange(event: ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) {
    const { name, value, type } = event.target
    const nextValue = type === 'checkbox' ? (event.target as HTMLInputElement).checked : value
    setForm((previous) => ({ ...previous, [name]: nextValue }))
    setErrors((previous) => ({ ...previous, [name]: undefined }))
    setServerError(null)
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const found = validateBenefit(form, isNew)
    setErrors(found)
    const firstInvalid = Object.keys(found)[0]
    if (firstInvalid) {
      document.getElementById(`${idPrefix}-${firstInvalid}`)?.focus()
      return
    }

    setIsSaving(true)
    const error = await onSubmit(form)
    setIsSaving(false)
    if (error) setServerError(error)
  }

  return (
    <form className="form-stack" onSubmit={handleSubmit} noValidate>
      <TextField
        id={`${idPrefix}-name`}
        label="Name"
        value={form.name}
        error={errors.name}
        placeholder="z. B. Wohngeld"
        onChange={handleChange}
      />
      <div className="form-field">
        <label htmlFor={`${idPrefix}-description`}>Beschreibung</label>
        <textarea
          id={`${idPrefix}-description`}
          name="description"
          rows={4}
          value={form.description}
          onChange={handleChange}
          aria-invalid={errors.description ? true : undefined}
          aria-describedby={`${idPrefix}-description-hint${errors.description ? ` ${idPrefix}-description-error` : ''}`}
        />
        <span id={`${idPrefix}-description-hint`} className="form-hint">
          Diesen Text sehen Azubis im Ergebnis. {form.description.length} / 2000 Zeichen
        </span>
        {errors.description && (
          <span id={`${idPrefix}-description-error`} className="form-error">{errors.description}</span>
        )}
      </div>
      <div className="form-grid">
        <TextField
          id={`${idPrefix}-applicationUrl`}
          label="Link zum Antrag"
          type="url"
          value={form.applicationUrl}
          error={errors.applicationUrl}
          placeholder="https://…"
          onChange={handleChange}
        />
        <TextField
          id={`${idPrefix}-source`}
          label="Rechtsquelle"
          type="url"
          value={form.source}
          error={errors.source}
          placeholder="https://www.gesetze-im-internet.de/…"
          onChange={handleChange}
        />
      </div>
      <div className="form-grid">
        {isNew ? (
          <p className="form-hint admin-date-hint">Neue Leistungen gelten ab heute.</p>
        ) : (
          <TextField
            id={`${idPrefix}-validFrom`}
            label="Gültig ab"
            type="date"
            value={form.validFrom}
            error={errors.validFrom}
            onChange={handleChange}
          />
        )}
        <TextField
          id={`${idPrefix}-validUntil`}
          label="Gültig bis"
          type="date"
          value={form.validUntil}
          error={errors.validUntil}
          hint="Leer lassen, wenn kein Ende bekannt ist."
          onChange={handleChange}
        />
      </div>
      <label className="switch-option">
        <input type="checkbox" name="isActive" checked={form.isActive} onChange={handleChange} />
        <span className="switch" aria-hidden="true" />
        <span>
          <strong>Aktiv</strong>
          <span className="form-hint"> – nur aktive Leistungen erscheinen im Check</span>
        </span>
      </label>

      {serverError && (
        <p className="alert alert-error" role="alert">
          <AlertIcon size={18} />
          {serverError}
        </p>
      )}

      <div className="settings-actions">
        <button type="button" className="btn btn-quiet" onClick={onCancel}>Abbrechen</button>
        <button type="submit" className="btn btn-primary" disabled={isSaving}>
          {isSaving && <span className="spinner" aria-hidden="true" />}
          {submitLabel}
        </button>
      </div>
    </form>
  )
}

type RuleEditorProps = {
  idPrefix: string
  initial?: AdminRule
  onSubmit: (rule: { field: RuleField; operator: RuleOperator; value: string }) => Promise<string | null>
  onCancel: () => void
}

// Eine Regel anlegen oder ändern: Feld → passende Operatoren → passendes Eingabefeld
function RuleEditor({ idPrefix, initial, onSubmit, onCancel }: RuleEditorProps) {
  const [field, setField] = useState<RuleField>(initial?.field ?? 'Age')
  const [operator, setOperator] = useState<RuleOperator>(initial?.operator ?? 'LessThan')
  const [value, setValue] = useState(initial?.value ?? '')
  const [error, setError] = useState<string | null>(null)
  const [isSaving, setIsSaving] = useState(false)

  const info = ruleFields[field]
  const operators = allowedOperators(field)

  function handleFieldChange(event: ChangeEvent<HTMLSelectElement>) {
    const nextField = event.target.value as RuleField
    setField(nextField)
    // Operator und Wert passend zum neuen Feld zurücksetzen
    if (!allowedOperators(nextField).includes(operator)) setOperator(allowedOperators(nextField)[0])
    if (ruleFields[nextField].kind !== info.kind) setValue(defaultValue(nextField))
    setError(null)
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const found = validateRuleValue(field, value)
    if (found) {
      setError(found)
      document.getElementById(`${idPrefix}-value`)?.focus()
      return
    }
    setIsSaving(true)
    const serverError = await onSubmit({ field, operator, value: value.trim() })
    setIsSaving(false)
    if (serverError) setError(serverError)
  }

  return (
    <form className="rule-editor" onSubmit={handleSubmit} noValidate>
      <div className="rule-editor-fields">
        <div className="form-field">
          <label htmlFor={`${idPrefix}-field`}>Feld</label>
          <select id={`${idPrefix}-field`} value={field} onChange={handleFieldChange}>
            {(Object.keys(ruleFields) as RuleField[]).map((key) => (
              <option key={key} value={key}>{ruleFields[key].label}</option>
            ))}
          </select>
        </div>
        <div className="form-field">
          <label htmlFor={`${idPrefix}-operator`}>Bedingung</label>
          <select
            id={`${idPrefix}-operator`}
            value={operator}
            onChange={(event) => setOperator(event.target.value as RuleOperator)}
          >
            {operators.map((key) => (
              <option key={key} value={key}>{ruleOperators[key].label}</option>
            ))}
          </select>
        </div>
        <div className="form-field">
          <label htmlFor={`${idPrefix}-value`}>Wert</label>
          {info.kind === 'number' && (
            <div className="input-unit" data-unit={info.unit}>
              <input
                id={`${idPrefix}-value`}
                type="number"
                inputMode="decimal"
                min={0}
                step="any"
                value={value}
                autoComplete="off"
                onChange={(event) => {
                  setValue(event.target.value)
                  setError(null)
                }}
                aria-invalid={error ? true : undefined}
                aria-describedby={error ? `${idPrefix}-error` : undefined}
              />
            </div>
          )}
          {info.kind === 'boolean' && (
            <select id={`${idPrefix}-value`} value={value} onChange={(event) => setValue(event.target.value)}>
              <option value="true">Ja</option>
              <option value="false">Nein</option>
            </select>
          )}
          {info.kind === 'trainingType' && (
            <select id={`${idPrefix}-value`} value={value} onChange={(event) => setValue(event.target.value)}>
              {Object.entries(trainingTypeLabels).map(([key, label]) => (
                <option key={key} value={key}>{label}</option>
              ))}
            </select>
          )}
        </div>
      </div>
      {error && <span id={`${idPrefix}-error`} className="form-error">{error}</span>}
      <div className="rule-editor-actions">
        <button type="button" className="btn btn-quiet btn-sm" onClick={onCancel}>Abbrechen</button>
        <button type="submit" className="btn btn-primary btn-sm" disabled={isSaving}>
          {isSaving && <span className="spinner" aria-hidden="true" />}
          {initial ? 'Regel speichern' : 'Regel hinzufügen'}
        </button>
      </div>
    </form>
  )
}

type RulesSectionProps = {
  benefit: AdminBenefit
  authFetch: AuthFetch
  onChanged: (notice: Notice) => Promise<void>
}

function RulesSection({ benefit, authFetch, onChanged }: RulesSectionProps) {
  const [editingId, setEditingId] = useState<number | 'new' | null>(null)
  const idBase = useId()

  async function saveRule(
    rule: { field: RuleField; operator: RuleOperator; value: string },
    existing?: AdminRule,
  ): Promise<string | null> {
    try {
      const response = existing
        ? await authFetch(`${RULE_API}/${existing.id}`, jsonRequest('PUT', { benefitId: benefit.id, ...rule }))
        : await authFetch(`${RULE_API}/${benefit.id}`, jsonRequest('POST', rule))
      if (!response.ok) return await readProblem(response, 'Die Regel konnte nicht gespeichert werden.')
      setEditingId(null)
      await onChanged({ type: 'success', text: `Regel „${describeRule(rule)}“ gespeichert.` })
      return null
    } catch {
      return 'Der Server antwortet nicht. Bitte später erneut versuchen.'
    }
  }

  async function deleteRule(rule: AdminRule) {
    try {
      const response = await authFetch(`${RULE_API}/${rule.id}`, { method: 'DELETE' })
      if (!response.ok) throw new Error()
      await onChanged({ type: 'success', text: `Regel „${describeRule(rule)}“ entfernt.` })
    } catch {
      await onChanged({ type: 'error', text: 'Die Regel konnte nicht entfernt werden.' })
    }
  }

  return (
    <section className="admin-rules" aria-labelledby={`${idBase}-rules`}>
      <div className="admin-rules-head">
        <h3 id={`${idBase}-rules`}>Regeln</h3>
        <p className="form-hint">Die Leistung erscheint nur, wenn alle Regeln erfüllt sind.</p>
      </div>

      {benefit.rules.length === 0 && editingId !== 'new' && (
        <p className="alert alert-warning">
          <AlertIcon size={18} />
          Ohne Regeln wird diese Leistung jedem Azubi angezeigt.
        </p>
      )}

      <ul className="admin-rule-list">
        {benefit.rules.map((rule) =>
          editingId === rule.id ? (
            <li key={rule.id}>
              <RuleEditor
                idPrefix={`${idBase}-rule-${rule.id}`}
                initial={rule}
                onSubmit={(next) => saveRule(next, rule)}
                onCancel={() => setEditingId(null)}
              />
            </li>
          ) : (
            <li key={rule.id} className="admin-rule-row">
              <span className="admin-rule-text">{describeRule(rule)}</span>
              <span className="admin-rule-actions">
                <button
                  type="button"
                  className="icon-button"
                  aria-label={`Regel „${describeRule(rule)}“ bearbeiten`}
                  onClick={() => setEditingId(rule.id)}
                >
                  <PencilIcon size={16} />
                </button>
                <ConfirmButton
                  label="Entfernen"
                  question="Regel entfernen?"
                  confirmLabel="Entfernen"
                  className="btn btn-quiet btn-sm"
                  onConfirm={() => deleteRule(rule)}
                />
              </span>
            </li>
          ),
        )}
      </ul>

      {editingId === 'new' ? (
        <RuleEditor
          idPrefix={`${idBase}-rule-new`}
          onSubmit={(rule) => saveRule(rule)}
          onCancel={() => setEditingId(null)}
        />
      ) : (
        <button type="button" className="btn btn-secondary btn-sm admin-add-rule" onClick={() => setEditingId('new')}>
          + Regel hinzufügen
        </button>
      )}
    </section>
  )
}

type BenefitCardProps = {
  benefit: AdminBenefit
  isOpen: boolean
  authFetch: AuthFetch
  onToggleOpen: () => void
  onChanged: (notice: Notice) => Promise<void>
}

function BenefitCard({ benefit, isOpen, authFetch, onToggleOpen, onChanged }: BenefitCardProps) {
  const [isEditing, setIsEditing] = useState(false)
  const [isToggling, setIsToggling] = useState(false)
  const panelId = useId()

  async function updateBenefit(form: BenefitForm): Promise<string | null> {
    try {
      const response = await authFetch(
        `${BENEFIT_API}/${benefit.id}`,
        jsonRequest('PUT', benefitPayload(benefit.id, form)),
      )
      if (!response.ok) return await readProblem(response, 'Die Leistung konnte nicht gespeichert werden.')
      setIsEditing(false)
      await onChanged({ type: 'success', text: `„${form.name.trim()}“ gespeichert.` })
      return null
    } catch {
      return 'Der Server antwortet nicht. Bitte später erneut versuchen.'
    }
  }

  async function toggleActive() {
    setIsToggling(true)
    const form = { ...benefitToForm(benefit), isActive: !benefit.isActive }
    const error = await updateBenefit(form)
    setIsToggling(false)
    if (error) await onChanged({ type: 'error', text: error })
  }

  async function deleteBenefit() {
    try {
      const response = await authFetch(`${BENEFIT_API}/${benefit.id}`, { method: 'DELETE' })
      if (!response.ok) throw new Error()
      await onChanged({ type: 'success', text: `„${benefit.name}“ wurde gelöscht.` })
    } catch {
      await onChanged({ type: 'error', text: 'Die Leistung konnte nicht gelöscht werden.' })
    }
  }

  const ruleCount = benefit.rules.length
  const period = benefit.validUntil
    ? `${formatDate(benefit.validFrom)} – ${formatDate(benefit.validUntil)}`
    : `ab ${formatDate(benefit.validFrom)}`

  return (
    <li className={benefit.isActive ? 'admin-benefit' : 'admin-benefit is-inactive'}>
      <div className="admin-benefit-head">
        <button
          type="button"
          className="admin-benefit-toggle"
          aria-expanded={isOpen}
          aria-controls={panelId}
          onClick={onToggleOpen}
        >
          <span className="admin-benefit-title">
            <span className="admin-benefit-name">{benefit.name}</span>
            <span className="admin-benefit-meta">
              Gültig {period} · {ruleCount === 1 ? '1 Regel' : `${ruleCount} Regeln`}
            </span>
          </span>
          <span className="admin-chevron" aria-hidden="true" />
        </button>

        <label className="switch-option switch-compact">
          <input
            type="checkbox"
            checked={benefit.isActive}
            disabled={isToggling}
            onChange={toggleActive}
            aria-label={`${benefit.name} ${benefit.isActive ? 'deaktivieren' : 'aktivieren'}`}
          />
          <span className="switch" aria-hidden="true" />
          <span className="switch-label">{benefit.isActive ? 'Aktiv' : 'Inaktiv'}</span>
        </label>
      </div>

      {!isOpen && ruleCount === 0 && (
        <p className="admin-no-rules">Keine Regeln – wird jedem Azubi angezeigt</p>
      )}

      {!isOpen && ruleCount > 0 && (
        <ul className="admin-rule-chips" aria-label="Regeln">
          {benefit.rules.map((rule) => <li key={rule.id}>{describeRule(rule)}</li>)}
        </ul>
      )}

      {isOpen && (
        <div id={panelId} className="admin-benefit-panel">
          {isEditing ? (
            <BenefitEditor
              idPrefix={`benefit-${benefit.id}`}
              initial={benefitToForm(benefit)}
              isNew={false}
              submitLabel="Änderungen speichern"
              onSubmit={updateBenefit}
              onCancel={() => setIsEditing(false)}
            />
          ) : (
            <div className="admin-benefit-details">
              <p>{benefit.description}</p>
              <div className="admin-links">
                <a href={benefit.applicationUrl} target="_blank" rel="noopener noreferrer" className="text-link">
                  Antrag <ExternalIcon size={14} />
                  <span className="sr-only"> (öffnet in neuem Tab)</span>
                </a>
                <a href={benefit.source} target="_blank" rel="noopener noreferrer" className="text-link">
                  Quelle <ExternalIcon size={14} />
                  <span className="sr-only"> (öffnet in neuem Tab)</span>
                </a>
              </div>
              <div className="admin-benefit-actions">
                <ConfirmButton
                  label="Leistung löschen"
                  question={`„${benefit.name}“ mit allen Regeln löschen?`}
                  confirmLabel="Löschen"
                  className="btn btn-quiet btn-sm admin-delete"
                  onConfirm={deleteBenefit}
                />
                <button type="button" className="btn btn-secondary btn-sm" onClick={() => setIsEditing(true)}>
                  <PencilIcon size={16} />
                  Bearbeiten
                </button>
              </div>
            </div>
          )}

          <RulesSection benefit={benefit} authFetch={authFetch} onChanged={onChanged} />
        </div>
      )}
    </li>
  )
}

function Panel({ title, description, children }: { title: string; description: string; children: ReactNode }) {
  return (
    <section className="settings-card">
      <div className="settings-card-header">
        <h2>{title}</h2>
        <p>{description}</p>
      </div>
      {children}
    </section>
  )
}

// Verwaltung: Leistungen und ihre Regeln anlegen, ändern, aktivieren und löschen
export function AdminPage() {
  const { authFetch } = useAuth()
  const [benefits, setBenefits] = useState<AdminBenefit[]>([])
  const [isLoading, setIsLoading] = useState(true)
  const [loadError, setLoadError] = useState<string | null>(null)
  const [notice, setNotice] = useState<Notice>(null)
  const [openIds, setOpenIds] = useState<Set<number>>(() => new Set())
  const [isCreating, setIsCreating] = useState(false)
  const [search, setSearch] = useState('')
  const [filter, setFilter] = useState<Filter>('all')

  const fetchBenefits = useCallback(async (): Promise<AdminBenefit[]> => {
    const response = await authFetch(BENEFIT_API, { signal: AbortSignal.timeout(15_000) })
    if (response.status === 403) throw new Error('Für diese Seite brauchst du die Rolle Admin.')
    if (!response.ok) throw new Error('Die Leistungen konnten nicht geladen werden.')
    return response.json()
  }, [authFetch])

  // Beim Öffnen laden
  useEffect(() => {
    let cancelled = false
    fetchBenefits()
      .then((data) => {
        if (!cancelled) setBenefits(data)
      })
      .catch((error: Error) => {
        if (!cancelled) setLoadError(error.message)
      })
      .finally(() => {
        if (!cancelled) setIsLoading(false)
      })
    return () => {
      cancelled = true
    }
  }, [fetchBenefits])

  // Nach jeder Änderung neu laden und Meldung zeigen
  const refresh = useCallback(
    async (next: Notice) => {
      try {
        setBenefits(await fetchBenefits())
        setLoadError(null)
      } catch (error) {
        setLoadError((error as Error).message)
      }
      setNotice(next)
    },
    [fetchBenefits],
  )

  async function createBenefit(form: BenefitForm): Promise<string | null> {
    try {
      const response = await authFetch(BENEFIT_API, jsonRequest('POST', benefitPayload(0, form)))
      if (!response.ok) return await readProblem(response, 'Die Leistung konnte nicht angelegt werden.')
      setIsCreating(false)
      await refresh({
        type: 'success',
        text: `„${form.name.trim()}“ angelegt. Füge jetzt Regeln hinzu, sonst sieht jeder Azubi diese Leistung.`,
      })
      return null
    } catch {
      return 'Der Server antwortet nicht. Bitte später erneut versuchen.'
    }
  }

  async function seed() {
    try {
      const response = await authFetch('/api/admin/AdminSeed', { method: 'POST' })
      if (!response.ok) throw new Error()
      const result: { seeded: boolean; benefitCount: number } = await response.json()
      await refresh(
        result.seeded
          ? { type: 'success', text: `Startdaten geladen: ${result.benefitCount} Leistungen.` }
          : { type: 'error', text: 'Es gibt schon Leistungen. Startdaten werden nur in eine leere Datenbank geladen.' },
      )
    } catch {
      await refresh({ type: 'error', text: 'Die Startdaten konnten nicht geladen werden.' })
    }
  }

  async function wipe() {
    try {
      const response = await authFetch('/api/admin/AdminWipe', { method: 'DELETE' })
      if (!response.ok) throw new Error()
      const result: { benefitCount: number; ruleCount: number } = await response.json()
      setOpenIds(new Set())
      await refresh({
        type: 'success',
        text: `${result.benefitCount} Leistungen und ${result.ruleCount} Regeln gelöscht.`,
      })
    } catch {
      await refresh({ type: 'error', text: 'Die Daten konnten nicht gelöscht werden.' })
    }
  }

  function toggleOpen(id: number) {
    setOpenIds((previous) => {
      const next = new Set(previous)
      if (next.has(id)) next.delete(id)
      else next.add(id)
      return next
    })
  }

  const activeCount = benefits.filter((b) => b.isActive).length
  const ruleCount = benefits.reduce((sum, b) => sum + b.rules.length, 0)
  const query = search.trim().toLowerCase()
  const visible = benefits.filter(
    (b) =>
      (filter === 'all' || (filter === 'active') === b.isActive) &&
      (query === '' || b.name.toLowerCase().includes(query) || b.description.toLowerCase().includes(query)),
  )

  const filters: { value: Filter; label: string }[] = [
    { value: 'all', label: `Alle (${benefits.length})` },
    { value: 'active', label: `Aktiv (${activeCount})` },
    { value: 'inactive', label: `Inaktiv (${benefits.length - activeCount})` },
  ]

  return (
    <div className="admin-page container">
      <header className="admin-header">
        <div>
          <h1>Verwaltung</h1>
          <p>Hier pflegst du die Leistungen und Regeln, die der Anspruch-Check prüft.</p>
        </div>
        {!isCreating && (
          <button type="button" className="btn btn-primary" onClick={() => setIsCreating(true)}>
            + Neue Leistung
          </button>
        )}
      </header>

      <div aria-live="polite" className="admin-notice">
        <NoticeMessage notice={notice} />
      </div>

      {isCreating && (
        <Panel title="Neue Leistung" description="Lege zuerst die Leistung an, danach ihre Regeln.">
          <BenefitEditor
            idPrefix="new"
            initial={emptyBenefitForm}
            isNew
            submitLabel="Leistung anlegen"
            onSubmit={createBenefit}
            onCancel={() => setIsCreating(false)}
          />
        </Panel>
      )}

      <section className="admin-list-section" aria-labelledby="admin-list-title">
        <div className="admin-toolbar">
          <h2 id="admin-list-title" className="sr-only">Leistungen</h2>
          <div className="form-field admin-search">
            <label htmlFor="admin-search" className="sr-only">Leistungen durchsuchen</label>
            <input
              id="admin-search"
              type="search"
              placeholder="Leistung suchen…"
              value={search}
              autoComplete="off"
              onChange={(event) => setSearch(event.target.value)}
            />
          </div>
          <div className="segmented admin-filter" role="radiogroup" aria-label="Nach Status filtern">
            {filters.map((option) => (
              <label key={option.value} className={filter === option.value ? 'segment is-active' : 'segment'}>
                <input
                  type="radio"
                  name="admin-filter"
                  value={option.value}
                  checked={filter === option.value}
                  onChange={() => setFilter(option.value)}
                />
                {option.label}
              </label>
            ))}
          </div>
        </div>

        {isLoading ? (
          <div className="admin-skeleton" aria-label="Leistungen werden geladen">
            {Array.from({ length: 4 }, (_, index) => <span key={index} className="skeleton" />)}
          </div>
        ) : loadError ? (
          <p className="alert alert-error" role="alert">
            <AlertIcon size={18} />
            {loadError}
          </p>
        ) : benefits.length === 0 ? (
          <div className="empty-state">
            <span className="empty-state-icon" aria-hidden="true"><DocumentIcon size={28} /></span>
            <p className="empty-state-title">Noch keine Leistungen</p>
            <p>Lade die Startdaten oder lege die erste Leistung selbst an.</p>
            <button type="button" className="btn btn-secondary" onClick={seed}>Startdaten laden</button>
          </div>
        ) : visible.length === 0 ? (
          <p className="admin-empty-filter">Keine Leistung passt zu deiner Suche.</p>
        ) : (
          <ul className="admin-benefit-list">
            {visible.map((benefit) => (
              <BenefitCard
                key={benefit.id}
                benefit={benefit}
                isOpen={openIds.has(benefit.id)}
                authFetch={authFetch}
                onToggleOpen={() => toggleOpen(benefit.id)}
                onChanged={refresh}
              />
            ))}
          </ul>
        )}
      </section>

      {benefits.length > 0 && (
        <section className="settings-card settings-card-danger admin-danger" aria-labelledby="admin-danger-title">
          <div className="settings-card-header">
            <h2 id="admin-danger-title">Alle Daten zurücksetzen</h2>
            <p>
              Löscht alle {benefits.length} Leistungen und {ruleCount} Regeln. Danach kannst du die Startdaten
              neu laden. Profile, Ergebnisse und Konten bleiben erhalten.
            </p>
          </div>
          <div className="settings-actions">
            <ConfirmButton
              label="Alles löschen"
              question="Wirklich alle Leistungen und Regeln löschen?"
              confirmLabel="Endgültig löschen"
              className="btn btn-danger"
              onConfirm={wipe}
            />
          </div>
        </section>
      )}
    </div>
  )
}
