import { useState, type InputHTMLAttributes } from 'react'
import { EyeIcon, EyeOffIcon } from './Icons'

type PasswordInputProps = Omit<InputHTMLAttributes<HTMLInputElement>, 'type'>

// Passwortfeld mit Knopf zum Ein- und Ausblenden
export function PasswordInput(props: PasswordInputProps) {
  const [isVisible, setIsVisible] = useState(false)

  return (
    <div className="password-input">
      <input {...props} type={isVisible ? 'text' : 'password'} />
      <button
        type="button"
        className="password-toggle"
        aria-label={isVisible ? 'Passwort ausblenden' : 'Passwort anzeigen'}
        aria-pressed={isVisible}
        onClick={() => setIsVisible((visible) => !visible)}
      >
        {isVisible ? <EyeOffIcon size={20} /> : <EyeIcon size={20} />}
      </button>
    </div>
  )
}
