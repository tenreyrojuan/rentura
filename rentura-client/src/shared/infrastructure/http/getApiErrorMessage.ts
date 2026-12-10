import axios from 'axios'

interface ApiErrorPayload {
  message?: string
  detail?: string
}

export function getApiErrorMessage(error: unknown, fallback: string): string {
  if (axios.isAxiosError<ApiErrorPayload>(error)) {
    const message = error.response?.data?.message ?? error.response?.data?.detail
    if (typeof message === 'string' && message.trim().length > 0) {
      return message
    }
  }
  return fallback
}
