import { Navigate, Outlet, useLocation } from 'react-router'
import { PageLoader } from '../components/states'
import type { Role } from '../lib/api'
import { ForbiddenPage } from '../pages/StatusPages'
import { useAuth } from './AuthContext'

/** The API enforces the same rules; these guards only keep the interface honest. */
export function RequireAuth({ roles }: { roles?: Role[] }) {
  const { user, isLoading } = useAuth()
  const location = useLocation()

  if (isLoading) return <PageLoader />
  if (!user) return <Navigate to="/login" replace state={{ from: location.pathname + location.search }} />
  if (roles && !roles.includes(user.role)) return <main className="standalone"><ForbiddenPage /></main>
  return <Outlet />
}

export function GuestOnly() {
  const { user, isLoading } = useAuth()
  const location = useLocation()

  if (isLoading) return <PageLoader />
  if (user) return <Navigate to={destinationAfterLogin(location.state, user.role)} replace />
  return <Outlet />
}

function destinationAfterLogin(state: unknown, role: Role): string {
  const from = (state as { from?: unknown } | null)?.from
  if (typeof from === 'string' && from.startsWith('/') && !from.startsWith('//')) return from
  return role === 'Admin' ? '/admin' : role === 'Manager' ? '/manager' : '/'
}
