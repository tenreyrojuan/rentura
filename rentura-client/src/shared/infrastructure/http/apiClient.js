import axios from 'axios'
import { sessionStorage } from '../auth/sessionStorage'

const apiClient = axios.create({
  baseURL: import.meta.env.VITE_API_URL ?? 'http://localhost:3000/api',
  headers: { 'Content-Type': 'application/json' },
})

apiClient.interceptors.request.use((config) => {
  const token = sessionStorage.read().accessToken
  if (token) config.headers.Authorization = `Bearer ${token}`
  return config
})

apiClient.interceptors.response.use(
  (response) => response,
  async (error) => {
    if (error.response?.status !== 401 || error.config?._retry) {
      return Promise.reject(error)
    }

    const refreshToken = sessionStorage.read().refreshToken
    if (!refreshToken) return Promise.reject(error)

    error.config._retry = true
    try {
      const { data } = await axios.post(`${apiClient.defaults.baseURL}/auth/refresh`, {
        refreshToken,
      })
      sessionStorage.rotateTokens(data.accessToken, data.refreshToken)
      error.config.headers.Authorization = `Bearer ${data.accessToken}`
      return apiClient(error.config)
    } catch (refreshError) {
      sessionStorage.clear()
      return Promise.reject(refreshError)
    }
  },
)

export default apiClient
