import { useRoutes } from 'react-router-dom'
import { routes } from './routeConfig'

export function AppRoutes() {
  return useRoutes(routes)
}
