import { Navigate } from 'react-router-dom'
import { useAppContext } from '../context/useAppContext'

export function WorkspaceHome() {
  const { user } = useAppContext()
  return (
    <Navigate
      replace
      to={user?.role === 'TENANT' ? '/contratos' : '/resumen'}
    />
  )
}
