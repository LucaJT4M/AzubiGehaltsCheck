import { useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router'
import { AuthError } from '../auth/AuthContext'
import { useAuth } from '../auth/UseAuth'

// Passwortregeln wie im Backend (DTO + ASP.NET Identity)
const passwordRules = [
  { label: 'mindestens 10 Zeichen', test: (value: string) => value.length >= 10 },
  { label: 'ein Großbuchstabe', test: (value: string) => /[A-Z]/.test(value) },
  { label: 'ein Kleinbuchstabe', test: (value: string) => /[a-z]/.test(value) },
  { label: 'eine Ziffer', test: (value: string) => /\d/.test(value) },
  { label: 'ein Sonderzeichen (z. B. ! ? #)', test: (value: string) => /[^A-Za-z0-9]/.test(value) },
]

const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

function getRegisterErrorMessage(error: unknown): string {
  if (error instanceof AuthError) {
    if (error.status === 409) {
      return 'Mit dieser E-Mail-Adresse gibt es schon ein Konto. Melde dich an oder nutze eine andere Adresse.'
    }
    if (error.status === 400) {
      return 'Bitte prüfe deine Eingaben – das Passwort erfüllt nicht alle Anforderungen.'
    }
  }
  return 'Die Registrierung hat nicht geklappt. Bitte versuche es später noch einmal.'
}

export function RegisterPage() {
  const { register } = useAuth()
  const navigate = useNavigate()

  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [passwordRepeat, setPasswordRepeat] = useState('')
  const [acceptedPrivacy, setAcceptedPrivacy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [isSubmitting, setIsSubmitting] = useState(false)

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    // Zuerst alles lokal prüfen, erst dann zum Server
    if (!emailPattern.test(email.trim())) {
      setError('Bitte gib eine gültige E-Mail-Adresse ein.')
      return
    }
    if (!passwordRules.every((rule) => rule.test(password))) {
      setError('Das Passwort erfüllt noch nicht alle Anforderungen.')
      return
    }
    if (password !== passwordRepeat) {
      setError('Die beiden Passwörter stimmen nicht überein.')
      return
    }
    if (!acceptedPrivacy) {
      setError('Bitte bestätige, dass du die Datenschutzhinweise gelesen hast.')
      return
    }

    setIsSubmitting(true)
    setError(null)
    try {
      await register(email.trim(), password)
      navigate('/', { replace: true })
    } catch (caught) {
      setError(getRegisterErrorMessage(caught))
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <section className="auth-page">
      <div className="auth-card">
        <h1>Konto erstellen</h1>
        <p className="auth-intro">
          Mit einem Konto kannst du Ergebnisse speichern. Wir speichern nur deine E-Mail-Adresse – keinen Namen.
        </p>

        {error && <p className="check-error" role="alert">{error}</p>}

        <form className="check-form" onSubmit={handleSubmit} noValidate>
          <div className="form-field">
            <label htmlFor="email">E-Mail-Adresse</label>
            <input
              id="email"
              name="email"
              type="email"
              autoComplete="email"
              spellCheck={false}
              value={email}
              onChange={(event) => setEmail(event.target.value)}
            />
          </div>

          <div className="form-field">
            <label htmlFor="password">Passwort</label>
            <input
              id="password"
              name="password"
              type="password"
              autoComplete="new-password"
              aria-describedby="password-rules"
              value={password}
              onChange={(event) => setPassword(event.target.value)}
            />
            <ul id="password-rules" className="password-rules">
              {passwordRules.map((rule) => {
                const isMet = rule.test(password)
                return (
                  <li key={rule.label} className={isMet ? 'rule-met' : undefined}>
                    <span aria-hidden="true">{isMet ? '✓' : '○'}</span> {rule.label}
                    <span className="sr-only">{isMet ? ' (erfüllt)' : ' (noch nicht erfüllt)'}</span>
                  </li>
                )
              })}
            </ul>
          </div>

          <div className="form-field">
            <label htmlFor="passwordRepeat">Passwort wiederholen</label>
            <input
              id="passwordRepeat"
              name="passwordRepeat"
              type="password"
              autoComplete="new-password"
              value={passwordRepeat}
              onChange={(event) => setPasswordRepeat(event.target.value)}
            />
          </div>

          <label className="checkbox-option">
            <input
              type="checkbox"
              checked={acceptedPrivacy}
              onChange={(event) => setAcceptedPrivacy(event.target.checked)}
            />
            Ich habe die Datenschutzhinweise gelesen.
          </label>

          <button type="submit" className="button-primary" disabled={isSubmitting}>
            {isSubmitting ? 'Konto wird erstellt…' : 'Konto erstellen'}
          </button>
        </form>

        <p className="auth-switch">
          Schon registriert? <Link to="/login">Zur Anmeldung</Link>
        </p>
      </div>
    </section>
  )
}