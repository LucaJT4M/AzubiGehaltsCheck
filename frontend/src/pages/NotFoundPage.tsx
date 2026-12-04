import { Link } from 'react-router'

// Wird angezeigt, wenn keine Route passt
export function NotFoundPage() {
  return (
    <section className="not-found">
      <svg className="not-found-art" viewBox="0 0 240 200" aria-hidden="true">
        <circle cx="104" cy="92" r="62" fill="#F0FDFA" stroke="#0F766E" strokeWidth="12" />
        <path d="M150 138 196 184" stroke="#0F766E" strokeWidth="18" strokeLinecap="round" />
        <text x="104" y="114" textAnchor="middle" fontSize="64" fontWeight="800" fill="#0F766E">?</text>
        <circle cx="200" cy="40" r="14" fill="#FBBF24" />
        <circle cx="200" cy="40" r="8" fill="none" stroke="#D97706" strokeWidth="3" />
      </svg>

      <h1>Diese Seite gibt es nicht</h1>
      <p>Vielleicht ist der Link veraltet oder vertippt. Hier geht es weiter:</p>

      <div className="not-found-actions">
        <Link to="/" className="btn btn-primary">Zur Startseite</Link>
        <Link to="/check" className="btn btn-secondary">Anspruch prüfen</Link>
      </div>
    </section>
  )
}
