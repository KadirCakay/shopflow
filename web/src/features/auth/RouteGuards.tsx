import { Navigate, Outlet, useLocation } from 'react-router'
import { Spinner } from '../../components/States'
import { useAuth } from './AuthContext'

/** Renders child routes only for signed-in users; others go to /login and come back afterwards. */
export function RequireAuth() {
  const { user, isRestoring } = useAuth()
  const location = useLocation()
  if (isRestoring) return <Spinner label="Restoring session…" />
  if (!user) return <Navigate to="/login" replace state={{ from: location.pathname + location.search }} />
  return <Outlet />
}

export function RequireAdmin() {
  const { user, isAdmin, isRestoring } = useAuth()
  if (isRestoring) return <Spinner label="Restoring session…" />
  if (!user) return <Navigate to="/login" replace state={{ from: '/admin' }} />
  if (!isAdmin) return <Navigate to="/" replace />
  return <Outlet />
}
