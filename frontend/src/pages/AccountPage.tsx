import { useEffect, useState, type ChangeEvent, type FormEvent, type ReactNode } from 'react'
import { Link, useNavigate } from 'react-router'
import { useAuth } from '../auth/UseAuth'
import {
  emptyProfileForm,
  formToProfile,
  profileToForm,
  validateProfile,
  type ProfileErrors,
  type ProfileForm,
} from '../profile/profile'

type Status = { type: 'success' | 'error'; text: string } | null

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

type YesNoSelectProps = {
  id: keyof ProfileForm
  label: string
  value: string
  onChange: (event: ChangeEvent<HTMLSelectElement>) => void
}

// Ja / Nein / Keine Angabe – für alle freiwilligen Ja-Nein-Fragen
function YesNoSelect({ id, label, value, onChange }: YesNoSelectProps) {
  return (
    <div className="form-field">
      <label htmlFor={id}>{label}</label>
      <select id={id} name={id} value={value} onChange={onChange}>
        <option value="">Keine Angabe</option>
        <option value="yes">Ja</option>
        <option value="no">Nein</option>
      </select>
    </div>
  )
}

type NumberFieldProps = {
  id: keyof ProfileForm
  label: string
  placeholder: string
  inputMode: 'numeric' | 'decimal'
  value: string
  error?: string
  onChange: (event: ChangeEvent<HTMLInputElement>) => void
}

// Zahlenfeld mit Fehlermeldung direkt darunter
function NumberField({ id, label, placeholder, inputMode, value, error, onChange }: NumberFieldProps) {
  return (
    <div className="form-field">
      <label htmlFor={id}>{label}</label>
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
      {error && <span id={`${id}-error`} className="form-error">{error}</span>}
    </div>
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
      setProfileStatus({ type: 'success', text: 'Deine Angaben wurden gespeichert.' })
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
    <div className="account-page">
      <header className="account-header">
        <span className="account-avatar" aria-hidden="true">{initial}</span>
        <div>
          <h1>Mein Konto</h1>
          <p>Angemeldet als <strong>{email}</strong></p>
        </div>
      </header>

      <SettingsCard
        id="profile"
        title="Meine Angaben"
        description="Alle Angaben sind freiwillig. Was du hier speicherst, tragen wir beim Anspruch-Check automatisch für dich ein."
      >
        {isProfileLoading ? (
          <p className="form-hint">Wird geladen…</p>
        ) : (
          <form className="settings-form" onSubmit={handleSaveProfile} noValidate>
            <div className="form-grid">
              <NumberField id="yearBorn" label="Geburtsjahr" placeholder="z. B. 2006" inputMode="numeric"
                value={profileForm.yearBorn} error={profileErrors.yearBorn} onChange={handleProfileChange} />

              <div className="form-field">
                <label htmlFor="trainingType">Art der Ausbildung</label>
                <select id="trainingType" name="trainingType"
                  value={profileForm.trainingType} onChange={handleProfileChange}>
                  <option value="">Keine Angabe</option>
                  <option value="InCompany">Betrieblich / dual</option>
                  <option value="SchoolBased">Schulisch</option>
                </select>
              </div>

              <NumberField id="grossSalary" label="Bruttovergütung pro Monat (€)" placeholder="z. B. 950"
                inputMode="decimal" value={profileForm.grossSalary} error={profileErrors.grossSalary}
                onChange={handleProfileChange} />

              <NumberField id="commuteKm" label="Arbeitsweg (km, einfach)" placeholder="z. B. 12"
                inputMode="decimal" value={profileForm.commuteKm} error={profileErrors.commuteKm}
                onChange={handleProfileChange} />

              <YesNoSelect id="livesWithParents" label="Wohnst du bei deinen Eltern?"
                value={profileForm.livesWithParents} onChange={handleProfileChange} />
              <YesNoSelect id="isMarried" label="Bist du verheiratet?"
                value={profileForm.isMarried} onChange={handleProfileChange} />
              <YesNoSelect id="childrenInHousehold" label="Leben Kinder in deinem Haushalt?"
                value={profileForm.childrenInHousehold} onChange={handleProfileChange} />
              <YesNoSelect id="previousQualification" label="Hast du schon eine Ausbildung abgeschlossen?"
                value={profileForm.previousQualification} onChange={handleProfileChange} />
            </div>

            {profileStatus && (
              <p className={profileStatus.type === 'success' ? 'form-success' : 'check-error'} role="status">
                {profileStatus.text}
              </p>
            )}

            <div className="settings-actions">
              <button type="button" className="button-outline-dark" onClick={handleDeleteProfile}>
                Angaben löschen
              </button>
              <button type="submit" className="button-primary" disabled={isSavingProfile}>
                {isSavingProfile ? 'Wird gespeichert…' : 'Angaben speichern'}
              </button>
            </div>
          </form>
        )}
      </SettingsCard>

      <div className="settings-row">
        <SettingsCard id="email" title="E-Mail-Adresse ändern">
          <form className="settings-form" onSubmit={preventSubmit} noValidate>
            <div className="form-field">
              <label htmlFor="newEmail">Neue E-Mail-Adresse</label>
              <input id="newEmail" name="newEmail" type="email" autoComplete="email" spellCheck={false} />
            </div>
            <div className="form-field">
              <label htmlFor="emailPassword">Aktuelles Passwort</label>
              <input id="emailPassword" name="currentPassword" type="password" autoComplete="current-password" />
              <span className="form-hint">Zur Sicherheit bestätigst du die Änderung mit deinem Passwort.</span>
            </div>
            <div className="settings-actions">
              <button type="submit" className="button-primary">E-Mail ändern</button>
            </div>
          </form>
        </SettingsCard>

        <SettingsCard id="password" title="Passwort ändern">
          <form className="settings-form" onSubmit={preventSubmit} noValidate>
            <div className="form-field">
              <label htmlFor="currentPassword">Aktuelles Passwort</label>
              <input id="currentPassword" name="currentPassword" type="password" autoComplete="current-password" />
            </div>
            <div className="form-field">
              <label htmlFor="newPassword">Neues Passwort</label>
              <input id="newPassword" name="newPassword" type="password" autoComplete="new-password" />
              <span className="form-hint">Mindestens 10 Zeichen mit Groß- und Kleinbuchstaben, Ziffer und Sonderzeichen.</span>
            </div>
            <div className="form-field">
              <label htmlFor="newPasswordRepeat">Neues Passwort wiederholen</label>
              <input id="newPasswordRepeat" name="newPasswordRepeat" type="password" autoComplete="new-password" />
            </div>
            <div className="settings-actions">
              <button type="submit" className="button-primary">Passwort ändern</button>
            </div>
          </form>
        </SettingsCard>
      </div>

      <SettingsCard id="results" title="Gespeicherte Ergebnisse">
        <div className="empty-state">
          <p><strong>Noch keine Ergebnisse gespeichert.</strong></p>
          <p>Nach einem Anspruch-Check kannst du dein Ergebnis hier speichern.</p>
          <Link to="/check" className="button-primary">Jetzt prüfen</Link>
        </div>
      </SettingsCard>

      <SettingsCard
        id="delete"
        title="Konto löschen"
        description="Dein Konto und alle gespeicherten Daten (Angaben und Ergebnisse) werden endgültig gelöscht. Das kann nicht rückgängig gemacht werden."
        danger
      >
        {deleteError && <p className="check-error" role="alert">{deleteError}</p>}
        <div className="settings-actions settings-actions-start">
          <button type="button" className="button-danger" onClick={handleDeleteAccount}>
            Konto endgültig löschen
          </button>
        </div>
      </SettingsCard>
    </div>
  )
}