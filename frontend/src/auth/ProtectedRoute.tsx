import { Navigate, Outlet, useLocation } from 'react-router'
import { useAuth } from './UseAuth'

type ProtectedRouteProps = {
  requiredRole?: string // z. B. "Admin"; ohne Angabe reicht angemeldet sein
}

// Lässt die inneren Routen nur für angemeldete Nutzer (ggf. mit Rolle) durch
export function ProtectedRoute({ requiredRole }: ProtectedRouteProps) {
  const { user, isLoading } = useAuth()
  const location = useLocation()

  // Noch unklar, ob jemand angemeldet ist → warten statt sofort umzuleiten
  if (isLoading) {
    return (
      <div className="page-loading" role="status">
        <span className="spinner spinner-lg" aria-hidden="true" />
        Wird geladen…
      </div>
    )
  }

  if (!user) {
    // Zum Login und danach zurück zu dieser Seite
    return <Navigate to="/login" replace state={{ from: location.pathname }} />
  }

  if (requiredRole && !user.roles.includes(requiredRole)) {
    return <Navigate to="/" replace />
  }

  return <Outlet />
}
