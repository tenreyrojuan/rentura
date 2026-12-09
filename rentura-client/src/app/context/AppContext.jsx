import { useMemo, useState } from 'react'
import { AppContext } from './context'
import { authService } from '../../features/auth/infrastructure/authService'
import { sessionStorage } from '../../shared/infrastructure/auth/sessionStorage'

export function AppProvider({ children }) {
  const [session, setSession] = useState(() => sessionStorage.read())
  const [locale, setLocale] = useState(() => localStorage.getItem('rentura.locale') ?? 'es-AR')

  const value = useMemo(
    () => ({
      user: session.user,
      accessToken: session.accessToken,
      isAuthenticated: Boolean(session.accessToken && session.user),
      organizationId: session.organizationId,
      locale,
      async login(credentials) {
        const nextSession = await authService.login(credentials)
        sessionStorage.save(nextSession)
        setSession(sessionStorage.read())
        return nextSession
      },
      async logout() {
        const refreshToken = sessionStorage.read().refreshToken
        try {
          if (refreshToken) await authService.logout(refreshToken)
        } finally {
          sessionStorage.clear()
          setSession(sessionStorage.read())
        }
      },
      changeLocale(nextLocale) {
        localStorage.setItem('rentura.locale', nextLocale)
        setLocale(nextLocale)
      },
    }),
    [locale, session],
  )

  return <AppContext.Provider value={value}>{children}</AppContext.Provider>
}
