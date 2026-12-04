import { useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router'
import { AuthError } from '../auth/AuthContext'
import { useAuth } from '../auth/UseAuth'
import { AuthShell } from '../components/AuthShell'
import { AlertIcon, CheckIcon } from '../components/Icons'
import { PasswordInput } from '../components/PasswordInput'

// Passwortregeln wie im Backend (DTO + ASP.NET Identity)
const passwordRules = [
  { label: 'mindestens 10 Zeichen', test: (value: string) => value.length >= 10 },
  { label: 'ein Großbuchstabe', test: (value: string) => /[A-Z]/.test(value) },
  { label: 'ein Kleinbuchstabe', test: (value: string) => /[a-z]/.test(value) },
  { label: 'eine Ziffer', test: (value: string) => /\d/.test(value) },
  { label: 'ein Sonderzeichen (z. B. ! ? #)', test: (value: string) => /[^A-Za-z0-9]/.test(value) },
]

const strengthLabels = ['Noch leer', 'Sehr schwach', 'Schwach', 'Mittel', 'Fast geschafft', 'Stark']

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

  const metRules = passwordRules.filter((rule) => rule.test(password)).length
  const strength = password === '' ? 0 : metRules
  // Erst meckern, wenn die Wiederholung mindestens so lang ist wie das Passwort
  const repeatMismatch =
    passwordRepeat.length > 0 && passwordRepeat.length >= password.length && password !== passwordRepeat

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    // Zuerst alles lokal prüfen, erst dann zum Server
    if (!emailPattern.test(email.trim())) {
      setError('Bitte gib eine gültige E-Mail-Adresse ein.')
      return
    }
    if (metRules < passwordRules.length) {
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
    <AuthShell
      title="Konto erstellen"
      intro="Wir speichern nur deine E-Mail-Adresse – keinen Namen."
    >
      {error && (
        <p className="alert alert-error" role="alert">
          <AlertIcon size={20} />
          {error}
        </p>
      )}

      <form className="form-stack" onSubmit={handleSubmit} noValidate>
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
          <PasswordInput
            id="password"
            name="password"
            autoComplete="new-password"
            aria-describedby="password-strength password-rules"
            value={password}
            onChange={(event) => setPassword(event.target.value)}
          />

          {/* Stärke-Balken: ein Segment pro erfüllter Regel */}
          <div className="strength" data-strength={strength} id="password-strength">
            <div className="strength-bar" aria-hidden="true">
              {passwordRules.map((rule, index) => (
                <span key={rule.label} className={index < strength ? 'is-on' : undefined} />
              ))}
            </div>
            <span className="strength-label">{strengthLabels[strength]}</span>
          </div>

          <ul id="password-rules" className="password-rules">
            {passwordRules.map((rule) => {
              const isMet = rule.test(password)
              return (
                <li key={rule.label} className={isMet ? 'rule-met' : undefined}>
                  <span className="rule-dot" aria-hidden="true">
                    {isMet && <CheckIcon size={12} />}
                  </span>
                  {rule.label}
                  <span className="sr-only">{isMet ? ' (erfüllt)' : ' (noch nicht erfüllt)'}</span>
                </li>
              )
            })}
          </ul>
        </div>

        <div className="form-field">
          <label htmlFor="passwordRepeat">Passwort wiederholen</label>
          <PasswordInput
            id="passwordRepeat"
            name="passwordRepeat"
            autoComplete="new-password"
            aria-invalid={repeatMismatch ? true : undefined}
            aria-describedby={repeatMismatch ? 'passwordRepeat-error' : undefined}
            value={passwordRepeat}
            onChange={(event) => setPasswordRepeat(event.target.value)}
          />
          {repeatMismatch && (
            <span id="passwordRepeat-error" className="form-error">
              Die Passwörter stimmen noch nicht überein.
            </span>
          )}
        </div>

        <label className="checkbox-option">
          <input
            type="checkbox"
            checked={acceptedPrivacy}
            onChange={(event) => setAcceptedPrivacy(event.target.checked)}
          />
          <span>Ich habe die Datenschutzhinweise gelesen.</span>
        </label>

        <button type="submit" className="btn btn-primary btn-block" disabled={isSubmitting}>
          {isSubmitting && <span className="spinner" aria-hidden="true" />}
          {isSubmitting ? 'Konto wird erstellt…' : 'Konto erstellen'}
        </button>
      </form>

      <p className="auth-switch">
        Schon registriert? <Link to="/login">Zur Anmeldung</Link>
      </p>
    </AuthShell>
  )
}
