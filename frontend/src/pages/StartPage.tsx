import type { CSSProperties } from 'react'
import { Link } from 'react-router'
import { useAuth } from '../auth/UseAuth'
import { CheckIcon, ClockIcon, ShieldIcon } from '../components/Icons'
import { useCountUp } from '../hooks/useCountUp'

const trustPoints = [
  { icon: <CheckIcon size={18} />, text: 'Kostenlos' },
  { icon: <ShieldIcon size={18} />, text: 'Ohne Anmeldung' },
  { icon: <ClockIcon size={18} />, text: 'In 2 Minuten' },
]

const exampleResults = [
  { name: 'Berufsausbildungsbeihilfe', authority: 'Agentur für Arbeit' },
  { name: 'Kindergeld', authority: 'Familienkasse' },
  { name: 'Fahrtkosten', authority: 'Steuererklärung' },
]

// Startseite: Foto im Hintergrund, links Einstieg, rechts ein Beispiel-Ergebnis,
// das beim Laden einmal "durchsucht" wird (Lupe läuft über die Liste)
export function StartPage() {
  const { user, isLoading } = useAuth()
  // Zähler startet, wenn die Lupe die erste Zeile erreicht
  const foundCount = useCountUp(exampleResults.length, 1700, 800)

  return (
    <section className="hero" aria-labelledby="hero-title">
      <div className="container hero-inner">
        <div className="hero-content">
          <p className="hero-badge">Für Azubis in ganz Deutschland</p>
          <h1 id="hero-title" className="hero-title">
            Vielleicht steht dir mehr zu, als du denkst.
          </h1>
          <p className="hero-text">
            Beantworte fünf kurze Fragen und sieh sofort, welche Zuschüsse du in deiner
            Ausbildung bekommen könntest – mit Link zum Antrag.
          </p>

          <div className="hero-actions">
            <Link to="/check" className="btn btn-bright btn-lg">Jetzt kostenlos prüfen</Link>
            {isLoading ? null : user ? (
              <Link to="/konto" className="btn btn-ghost-light btn-lg">Mein Konto</Link>
            ) : (
              <Link to="/login" className="btn btn-ghost-light btn-lg">Anmelden</Link>
            )}
          </div>

          <ul className="trust-list">
            {trustPoints.map((point) => (
              <li key={point.text}>
                {point.icon}
                {point.text}
              </li>
            ))}
          </ul>
        </div>

        <aside className="demo-card" aria-label="Beispiel für ein Ergebnis">
          <div className="demo-card-head">
            <span className="demo-card-label">Beispiel-Ergebnis</span>
            <span className="demo-card-pill">Orientierung</span>
          </div>

          <p className="demo-card-title" aria-hidden="true">
            <span className="demo-count">{foundCount}</span> Leistungen gefunden
          </p>
          <p className="sr-only">{exampleResults.length} Leistungen gefunden</p>

          <div className="demo-list-wrap">
            {/* Lupe, die einmal über die Liste läuft */}
            <span className="demo-lens" aria-hidden="true" />
            <ul className="demo-list">
            {exampleResults.map((result, index) => (
              <li
                key={result.name}
                className="demo-item"
                style={{ '--i': index } as CSSProperties}
              >
                <span className="demo-check" aria-hidden="true">
                  <CheckIcon size={16} />
                </span>
                <span className="demo-text">
                  <strong>{result.name}</strong>
                  <span>{result.authority}</span>
                </span>
                <span className="demo-link">Antrag</span>
              </li>
            ))}
            </ul>
          </div>

          <p className="demo-note">Bei jeder Leistung siehst du die Quelle und den Stand der Regeln.</p>
        </aside>
      </div>
    </section>
  )
}
