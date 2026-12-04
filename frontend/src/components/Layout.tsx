import { useEffect, useState } from 'react'
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router'
import { useAuth } from '../auth/UseAuth'
import { CloseIcon, MenuIcon, UserIcon } from './Icons'
import { Logo } from './Logo'

// Gemeinsamer Rahmen für alle Seiten: Kopfzeile und Inhalt.
// Auf der Startseite liegt die Kopfzeile durchsichtig über dem Foto
// und wird erst beim Scrollen weiß.
export function Layout() {
  const { user, isLoading, logout } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const isHome = location.pathname === '/'

  const [isScrolled, setIsScrolled] = useState(false)
  // Menü merkt sich, auf welcher Seite es geöffnet wurde → schließt sich beim Seitenwechsel von selbst
  const [menuOpenOn, setMenuOpenOn] = useState<string | null>(null)
  const isMenuOpen = menuOpenOn === location.pathname

  // Nur speichern, ob die Grenze überschritten ist – nicht jede Pixelposition
  useEffect(() => {
    const onScroll = () => setIsScrolled(window.scrollY > 12)
    onScroll()
    window.addEventListener('scroll', onScroll, { passive: true })
    return () => window.removeEventListener('scroll', onScroll)
  }, [])

  // Mobiles Menü mit Escape schließen
  useEffect(() => {
    if (!isMenuOpen) return
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') setMenuOpenOn(null)
    }
    window.addEventListener('keydown', onKeyDown)
    return () => window.removeEventListener('keydown', onKeyDown)
  }, [isMenuOpen])

  async function handleLogout() {
    await logout()
    navigate('/')
  }

  const headerClass = [
    'site-header',
    isHome && !isScrolled && !isMenuOpen ? 'site-header-overlay' : '',
    isScrolled ? 'site-header-scrolled' : '',
  ].join(' ')

  return (
    <div className={isHome ? 'layout layout-home' : 'layout'}>
      <a href="#main-content" className="skip-link">Zum Inhalt springen</a>

      <header className={headerClass}>
        <div className="container header-inner">
          <Link to="/" className="brand" aria-label="Azubi-Gehalt-Check – zur Startseite">
            <Logo />
            <span className="brand-name">
              Azubi<span className="brand-highlight">Gehalt</span>Check
            </span>
          </Link>

          <button
            type="button"
            className="menu-toggle"
            aria-expanded={isMenuOpen}
            aria-controls="main-nav"
            aria-label={isMenuOpen ? 'Menü schließen' : 'Menü öffnen'}
            onClick={() => setMenuOpenOn(isMenuOpen ? null : location.pathname)}
          >
            {isMenuOpen ? <CloseIcon size={24} /> : <MenuIcon size={24} />}
          </button>

          <nav
            id="main-nav"
            aria-label="Hauptnavigation"
            className={isMenuOpen ? 'main-nav main-nav-open' : 'main-nav'}
          >
            <NavLink to="/" end className="nav-link">Start</NavLink>
            <NavLink to="/check" className="nav-link">Anspruch prüfen</NavLink>
            <span className="nav-divider" aria-hidden="true" />

            {isLoading ? (
              <span className="nav-placeholder" aria-hidden="true" />
            ) : user ? (
              <>
                {user.roles.includes('Admin') && (
                  <NavLink to="/admin" className="nav-link">Verwaltung</NavLink>
                )}
                <NavLink to="/konto" className="nav-link nav-link-account">
                  <span className="nav-avatar" aria-hidden="true">
                    {user.email.charAt(0).toUpperCase()}
                  </span>
                  Mein Konto
                </NavLink>
                <button type="button" className="nav-logout" onClick={handleLogout}>
                  Abmelden
                </button>
              </>
            ) : (
              <Link to="/login" className="nav-login">
                <UserIcon size={18} />
                Anmelden
              </Link>
            )}
          </nav>
        </div>
      </header>

      <main id="main-content" tabIndex={-1}>
        <Outlet />
      </main>
    </div>
  )
}
