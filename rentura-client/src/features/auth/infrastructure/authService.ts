import apiClient from '../../../shared/infrastructure/http/apiClient'
import type {
  AuthSession,
  LoginCredentials,
} from '../../../shared/infrastructure/auth/sessionStorage'

export interface LogoutResponse {
  success: boolean
}

export const authService = {
  async login(credentials: LoginCredentials): Promise<AuthSession> {
    const response = await apiClient.post<AuthSession>('/auth/login', credentials)
    return response.data
  },
  async logout(refreshToken: string): Promise<void> {
    await apiClient.post<LogoutResponse>('/auth/logout', { refreshToken })
  },
}
