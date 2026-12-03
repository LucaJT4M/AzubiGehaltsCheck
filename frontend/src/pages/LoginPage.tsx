import { useState, type FormEvent } from 'react'
import { Link, useLocation, useNavigate } from 'react-router'
import { AuthError } from '../auth/AuthContext'
import { useAuth } from '../auth/UseAuth'

// Statuscode vom Server → verständliche deutsche Meldung
function getLoginErrorMessage(error: unknown): string {
  if (error instanceof AuthError) {
    if (error.status === 401) return 'E-Mail oder Passwort ist falsch.'
    if (error.status === 423) {
      return 'Zu viele Fehlversuche. Dein Konto ist vorübergehend gesperrt – bitte versuche es in einigen Minuten erneut.'
    }
  }
  return 'Die Anmeldung hat nicht geklappt. Bitte versuche es später noch einmal.'
}

export function LoginPage() {
  const { login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()

  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [isSubmitting, setIsSubmitting] = useState(false)

  // Nach dem Login zurück zur Seite, von der man kam (nutzen wir später für geschützte Seiten)
  const redirectTo = (location.state as { from?: string } | null)?.from ?? '/check'

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (email.trim() === '' || password === '') {
      setError('Bitte gib deine E-Mail-Adresse und dein Passwort ein.')
      return
    }

    setIsSubmitting(true)
    setError(null)
    try {
      await login(email.trim(), password)
      navigate(redirectTo, { replace: true })
    } catch (caught) {
      setError(getLoginErrorMessage(caught))
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <section className="auth-page">
      <div className="auth-card">
        <h1>Anmelden</h1>
        <p className="auth-intro">Melde dich an, um deine Ergebnisse zu speichern.</p>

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
              autoComplete="current-password"
              value={password}
              onChange={(event) => setPassword(event.target.value)}
            />
          </div>

          <button type="submit" className="button-primary" disabled={isSubmitting}>
            {isSubmitting ? 'Wird angemeldet…' : 'Anmelden'}
          </button>
        </form>

        <p className="auth-switch">
          Noch kein Konto? <Link to="/register">Jetzt registrieren</Link>
        </p>
      </div>
    </section>
  )
}