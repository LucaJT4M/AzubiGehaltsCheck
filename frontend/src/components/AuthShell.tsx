import type { ReactNode } from 'react'
import { CheckIcon } from './Icons'

type AuthShellProps = {
  title: string
  intro: string
  children: ReactNode
}

const accountBenefits = [
  'Ergebnisse speichern und später wieder ansehen',
  'Angaben einmal hinterlegen – der Check füllt sich selbst aus',
  'Nur deine E-Mail-Adresse, kein Name',
]

// Gemeinsamer Rahmen für Anmelden und Registrieren:
// links eine Farbfläche mit den Vorteilen eines Kontos, rechts das Formular
export function AuthShell({ title, intro, children }: AuthShellProps) {
  return (
    <section className="auth-page">
      <div className="auth-shell">
        <aside className="auth-aside">
          <div className="auth-aside-lens" aria-hidden="true" />
          <h2>Mit einem Konto geht es schneller</h2>
          <ul>
            {accountBenefits.map((benefit) => (
              <li key={benefit}>
                <span className="auth-aside-check" aria-hidden="true"><CheckIcon size={14} /></span>
                {benefit}
              </li>
            ))}
          </ul>
          <p className="auth-aside-note">Der Anspruch-Check funktioniert auch ohne Konto.</p>
        </aside>

        <div className="auth-main">
          <h1>{title}</h1>
          <p className="auth-intro">{intro}</p>
          {children}
        </div>
      </div>
    </section>
  )
}
