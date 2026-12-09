import apiClient from '../../../shared/infrastructure/http/apiClient'

export const authService = {
  async login(credentials) {
    const response = await apiClient.post('/auth/login', credentials)
    return response.data
  },
  async logout(refreshToken) {
    await apiClient.post('/auth/logout', { refreshToken })
  },
}
