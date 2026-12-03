import type { FormEvent, ReactNode } from 'react'
import { Link } from 'react-router'
import { useAuth } from '../auth/UseAuth'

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

// Ja / Nein / Keine Angabe – für alle freiwilligen Ja-Nein-Fragen
function YesNoSelect({ id, label }: { id: string; label: string }) {
  return (
    <div className="form-field">
      <label htmlFor={id}>{label}</label>
      <select id={id} name={id} defaultValue="">
        <option value="">Keine Angabe</option>
        <option value="yes">Ja</option>
        <option value="no">Nein</option>
      </select>
    </div>
  )
}

// Seite "Mein Konto": Profil, E-Mail, Passwort, Ergebnisse, Konto löschen
export function AccountPage() {
  const { user } = useAuth()
  const email = user?.email ?? ''
  const initial = email.charAt(0).toUpperCase()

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
        <form className="settings-form" onSubmit={preventSubmit} noValidate>
          <div className="form-grid">
            <div className="form-field">
              <label htmlFor="yearBorn">Geburtsjahr</label>
              <input id="yearBorn" name="yearBorn" type="number" inputMode="numeric"
                placeholder="z. B. 2006" autoComplete="off" />
            </div>

            <div className="form-field">
              <label htmlFor="trainingType">Art der Ausbildung</label>
              <select id="trainingType" name="trainingType" defaultValue="">
                <option value="">Keine Angabe</option>
                <option value="InCompany">Betrieblich / dual</option>
                <option value="SchoolBased">Schulisch</option>
              </select>
            </div>

            <div className="form-field">
              <label htmlFor="grossSalary">Bruttovergütung pro Monat (€)</label>
              <input id="grossSalary" name="grossSalary" type="number" inputMode="decimal"
                placeholder="z. B. 950" autoComplete="off" />
            </div>

            <div className="form-field">
              <label htmlFor="commuteKm">Arbeitsweg (km, einfach)</label>
              <input id="commuteKm" name="commuteKm" type="number" inputMode="decimal"
                placeholder="z. B. 12" autoComplete="off" />
            </div>

            <YesNoSelect id="livesWithParents" label="Wohnst du bei deinen Eltern?" />
            <YesNoSelect id="isMarried" label="Bist du verheiratet?" />
            <YesNoSelect id="childrenInHousehold" label="Leben Kinder in deinem Haushalt?" />
            <YesNoSelect id="previousQualification" label="Hast du schon eine Ausbildung abgeschlossen?" />
          </div>

          <div className="settings-actions">
            <button type="button" className="button-outline-dark">Angaben löschen</button>
            <button type="submit" className="button-primary">Angaben speichern</button>
          </div>
        </form>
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
        <div className="settings-actions settings-actions-start">
          <button type="button" className="button-danger">Konto endgültig löschen</button>
        </div>
      </SettingsCard>
    </div>
  )
}