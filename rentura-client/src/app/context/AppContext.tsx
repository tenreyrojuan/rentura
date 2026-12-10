import { type ReactNode, useMemo, useState } from 'react'
import { AppContext, type AppContextValue } from './context'
import { authService } from '../../features/auth/infrastructure/authService'
import {
  type AuthSession,
  type LoginCredentials,
  sessionStorage,
} from '../../shared/infrastructure/auth/sessionStorage'

export function AppProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState(() => sessionStorage.read())
  const [locale, setLocale] = useState(() => localStorage.getItem('rentura.locale') ?? 'es-AR')

  const value = useMemo<AppContextValue>(
    () => ({
      user: session.user,
      accessToken: session.accessToken,
      isAuthenticated: Boolean(session.accessToken && session.user),
      organizationId: session.organizationId,
      locale,
      async login(credentials: LoginCredentials): Promise<AuthSession> {
        const nextSession = await authService.login(credentials)
        sessionStorage.save(nextSession)
        setSession(sessionStorage.read())
        return nextSession
      },
      async logout(): Promise<void> {
        const refreshToken = sessionStorage.read().refreshToken
        try {
          if (refreshToken) await authService.logout(refreshToken)
        } finally {
          sessionStorage.clear()
          setSession(sessionStorage.read())
        }
      },
      changeLocale(nextLocale: string): void {
        localStorage.setItem('rentura.locale', nextLocale)
        setLocale(nextLocale)
      },
    }),
    [locale, session],
  )

  return <AppContext.Provider value={value}>{children}</AppContext.Provider>
}
