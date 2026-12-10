export type UserRole = 'OWNER' | 'TENANT'

export interface LoginCredentials {
  email: string
  password: string
  role: UserRole
}

export interface SessionUser {
  id: string
  email: string
  name: string
  role: UserRole
  organizationId: string
  organizationName: string
}

export interface AuthSession {
  accessToken: string
  refreshToken: string
  user: SessionUser
}

export interface StoredSession {
  accessToken: string | null
  refreshToken: string | null
  user: SessionUser | null
  organizationId: string | null
}

const keys = {
  accessToken: 'rentura.accessToken',
  refreshToken: 'rentura.refreshToken',
  user: 'rentura.user',
  organizationId: 'rentura.organizationId',
} as const

export const sessionStorage = {
  read(): StoredSession {
    const rawUser = localStorage.getItem(keys.user)
    let parsedUser: SessionUser | null = null

    if (rawUser) {
      try {
        parsedUser = JSON.parse(rawUser) as SessionUser
      } catch {
        parsedUser = null
      }
    }

    return {
      accessToken: localStorage.getItem(keys.accessToken),
      refreshToken: localStorage.getItem(keys.refreshToken),
      user: parsedUser,
      organizationId: localStorage.getItem(keys.organizationId),
    }
  },
  save(session: AuthSession): void {
    localStorage.setItem(keys.accessToken, session.accessToken)
    localStorage.setItem(keys.refreshToken, session.refreshToken)
    localStorage.setItem(keys.user, JSON.stringify(session.user))
    localStorage.setItem(keys.organizationId, session.user.organizationId)
  },
  setAccessToken(token: string): void {
    localStorage.setItem(keys.accessToken, token)
  },
  rotateTokens(accessToken: string, refreshToken: string): void {
    localStorage.setItem(keys.accessToken, accessToken)
    localStorage.setItem(keys.refreshToken, refreshToken)
  },
  clear(): void {
    Object.values(keys).forEach((key) => localStorage.removeItem(key))
  },
}
