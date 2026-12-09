const keys = {
  accessToken: 'rentura.accessToken',
  refreshToken: 'rentura.refreshToken',
  user: 'rentura.user',
  organizationId: 'rentura.organizationId',
}

export const sessionStorage = {
  read() {
    const user = localStorage.getItem(keys.user)
    return {
      accessToken: localStorage.getItem(keys.accessToken),
      refreshToken: localStorage.getItem(keys.refreshToken),
      user: user ? JSON.parse(user) : null,
      organizationId: localStorage.getItem(keys.organizationId),
    }
  },
  save(session) {
    localStorage.setItem(keys.accessToken, session.accessToken)
    localStorage.setItem(keys.refreshToken, session.refreshToken)
    localStorage.setItem(keys.user, JSON.stringify(session.user))
    localStorage.setItem(keys.organizationId, session.user.organizationId)
  },
  setAccessToken(token) {
    localStorage.setItem(keys.accessToken, token)
  },
  rotateTokens(accessToken, refreshToken) {
    localStorage.setItem(keys.accessToken, accessToken)
    localStorage.setItem(keys.refreshToken, refreshToken)
  },
  clear() {
    Object.values(keys).forEach((key) => localStorage.removeItem(key))
  },
}
