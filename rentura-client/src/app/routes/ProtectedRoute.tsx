import type { ReactNode } from 'react'
import { Navigate, Outlet, useLocation } from 'react-router-dom'
import type { UserRole } from '../../shared/infrastructure/auth/sessionStorage'
import { useAppContext } from '../context/useAppContext'

export interface ProtectedRouteProps {
  children?: ReactNode
  roles?: readonly UserRole[]
}

export function ProtectedRoute({ children, roles }: ProtectedRouteProps) {
  const { isAuthenticated, user } = useAppContext()
  const location = useLocation()

  if (!isAuthenticated || !user) {
    return (
      <Navigate
        replace
        state={{ from: location }}
        to="/login"
      />
    )
  }

  if (roles && !roles.includes(user.role)) {
    return (
      <Navigate
        replace
        to={user.role === 'TENANT' ? '/contratos' : '/resumen'}
      />
    )
  }

  return children ? <>{children}</> : <Outlet />
}
