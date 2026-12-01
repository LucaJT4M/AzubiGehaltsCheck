import { Link, NavLink, Outlet } from 'react-router'

// Gemeinsamer Rahmen für alle Seiten: Kopfzeile, Inhalt, Fußzeile.
export function Layout() {
  return (
    <div className="layout">
      <header className="site-header">
        <div className="container header-inner">
          <Link to="/" className="brand">
            <span className="brand-icon" aria-hidden="true">
              <svg width="18" height="18" viewBox="0 0 24 24" fill="none"
                stroke="currentColor" strokeWidth="2.5"
                strokeLinecap="round" strokeLinejoin="round">
                <path d="M20 6 9 17l-5-5" />
              </svg>
            </span>
            Azubi-Gehalt-Check
          </Link>

          <nav aria-label="Hauptnavigation" className="main-nav">
            <NavLink to="/" end>Start</NavLink>
            <NavLink to="/check">Anspruch prüfen</NavLink>
            <Link to="/check" className="button button-small">Jetzt prüfen</Link>
          </nav>
        </div>
      </header>

      <main>
        <Outlet />
      </main>

      <footer className="site-footer">
        <div className="container footer-inner">
          <span>Azubi-Gehalt-Check · Schulprojekt · keine Rechtsberatung</span>
        </div>
      </footer>
    </div>
  )
}