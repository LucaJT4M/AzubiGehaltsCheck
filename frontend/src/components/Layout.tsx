import { Link, NavLink, Outlet, useNavigate } from 'react-router'
import { useAuth } from '../auth/UseAuth'
import { Logo } from './Logo'


// Gemeinsamer Rahmen für alle Seiten: Kopfzeile, Inhalt, Fußzeile.
export function Layout() {
  const {user, isLoading, logout } = useAuth()
  const navigate = useNavigate()
  async function handleLogout() {
    await logout()
    navigate('/')
  }
  return (
    <div className="layout">
      <header className="site-header">
        <div className="container header-inner">
          <Link to="/" className="brand" aria-label="Azubi-Gehalt-Check – zur Startseite">
            <Logo />
            <span className="brand-name">
              Azubi<span className="brand-highlight">Gehalt</span>Check
            </span>
          </Link>

          <nav aria-label="Hauptnavigation" className="main-nav">
            <NavLink to="/" end className="nav-link">Start</NavLink>
            <NavLink to="/check" className="nav-link">Anspruch prüfen</NavLink>
            <span className="nav-divider" aria-hidden="true" />
            {isLoading ? null : user ? (
              <>
                <NavLink to="/konto" className="nav-link">Mein Konto</NavLink>
                <button type="button" className="logout-button" onClick={handleLogout}>
                  Abmelden
                </button>
              </>
            ) : (
              <Link to="/login" className="login-button">
                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor"
                strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
                <circle cx="12" cy="8" r="4" />
                <path d="M4 21c0-4.4 3.6-8 8-8s8 3.6 8 8" />
              </svg>
                Anmelden
              </Link>
            )}
          </nav>
        </div>
      </header>

      <main>
        <Outlet />
      </main>

      <footer className="site-footer">
        <div className="container footer-inner">
          <span>Azubi-Gehalt-Check · keine Rechtsberatung</span>
        </div>
      </footer>
    </div>
  )
}