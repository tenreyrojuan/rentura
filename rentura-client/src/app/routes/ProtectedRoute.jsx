import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAppContext } from '../context/useAppContext'

export function ProtectedRoute({ children, roles }) {
  const { isAuthenticated, user } = useAppContext()
  const location = useLocation()

  if (!isAuthenticated) {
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

  return children ?? <Outlet />
}
