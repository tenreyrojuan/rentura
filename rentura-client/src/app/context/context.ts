import { createContext } from 'react'
import type {
  AuthSession,
  LoginCredentials,
  SessionUser,
} from '../../shared/infrastructure/auth/sessionStorage'

export interface AppContextValue {
  user: SessionUser | null
  accessToken: string | null
  isAuthenticated: boolean
  organizationId: string | null
  locale: string
  login: (credentials: LoginCredentials) => Promise<AuthSession>
  logout: () => Promise<void>
  changeLocale: (nextLocale: string) => void
}

export const AppContext = createContext<AppContextValue | null>(null)
