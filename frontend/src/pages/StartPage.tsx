import { Link } from 'react-router'
import { useAuth } from '../auth/UseAuth'

// Häkchen-Symbol, wird mehrfach auf der Seite benutzt
function CheckIcon() {
  return (
    <svg width="18" height="18" viewBox="0 0 24 24" fill="none"
      stroke="currentColor" strokeWidth="2.5"
      strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <path d="M20 6 9 17l-5-5" />
    </svg>
  )
}

const trustPoints = ['kostenlos', 'ohne Anmeldung', 'in 2 Minuten']

const exampleResults = [
  { name: 'Berufsausbildungsbeihilfe', authority: 'Agentur für Arbeit' },
  { name: 'Kindergeld', authority: 'Familienkasse' },
  { name: 'Fahrtkosten', authority: 'Steuererklärung' },
]

// Startseite: Foto im Hintergrund, links Text und Buttons, rechts Beispiel-Ergebnis
export function StartPage() {
  const {user, isLoading } = useAuth()
  return (
    <section className="hero">
      <div className="hero-inner">

        {/* Linke Spalte */}
        <div className="hero-content">
          <span className="badge">Für Azubis in ganz Deutschland</span>
          <h1 className="hero-title">Vielleicht steht dir mehr zu, als du denkst.</h1>
          <p className="hero-text">
            Beantworte fünf kurze Fragen und sieh sofort, welche Zuschüsse du in
            deiner Ausbildung bekommen könntest – mit Link zum Antrag.
          </p>
          
          <div className="button-group">
            <Link to="/check" className="button button-primary">Jetzt kostenlos prüfen</Link>
            
            {/* Angemeldet → zum Konto, sonst → zur Anmeldung */}
            {isLoading ? null : user ?(
              <Link to="/konto" className="button button-outline">Mein Konto</Link>
              ) : (
                <Link to="/login" className="button button-outline">Anmelden</Link>
            )}
          </div>

          <ul className="trust-list">
            {trustPoints.map((point) => (
              <li key={point}><CheckIcon />{point}</li>
            ))}
          </ul>
        </div>

        {/* Rechte Spalte: Beispiel-Ergebnis */}
        <aside className="result-card" aria-label="Beispiel für ein Ergebnis">
          <span className="result-label">Beispiel-Ergebnis</span>
          <p className="result-title">3 Leistungen gefunden</p>
          <ul className="result-list">
            {exampleResults.map((result) => (
              <li key={result.name} className="result-item">
                <span className="result-check"><CheckIcon /></span>
                <span className="result-text">
                  <strong>{result.name}</strong>
                  <span>{result.authority}</span>
                </span>
                <span className="result-link">Antrag →</span>
              </li>
            ))}
          </ul>
          <p className="result-note">Orientierung, keine Rechtsberatung · Quelle bei jeder Leistung</p>
        </aside>

      </div>
    </section>
  )
}