import axios, { type AxiosError, type InternalAxiosRequestConfig } from 'axios'
import { type AuthSession, sessionStorage } from '../auth/sessionStorage'

interface RetryableRequestConfig extends InternalAxiosRequestConfig {
  _retry?: boolean
}

const apiClient = axios.create({
  baseURL: import.meta.env.VITE_API_URL ?? 'http://localhost:3000/api',
  headers: { 'Content-Type': 'application/json' },
})

apiClient.interceptors.request.use((config) => {
  const token = sessionStorage.read().accessToken
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }
  return config
})

apiClient.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    const originalConfig = error.config as RetryableRequestConfig | undefined
    if (error.response?.status !== 401 || !originalConfig || originalConfig._retry) {
      return Promise.reject(error)
    }

    const refreshToken = sessionStorage.read().refreshToken
    if (!refreshToken) {
      return Promise.reject(error)
    }

    originalConfig._retry = true
    try {
      const { data } = await axios.post<AuthSession>(
        `${apiClient.defaults.baseURL ?? ''}/auth/refresh`,
        { refreshToken },
      )
      sessionStorage.rotateTokens(data.accessToken, data.refreshToken)
      originalConfig.headers.Authorization = `Bearer ${data.accessToken}`
      return apiClient(originalConfig)
    } catch (refreshError) {
      sessionStorage.clear()
      return Promise.reject(refreshError)
    }
  },
)

export default apiClient
