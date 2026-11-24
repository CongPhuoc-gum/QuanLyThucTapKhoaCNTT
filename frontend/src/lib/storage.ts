import { STORAGE_KEYS } from '../config'
import type { LoginResponse } from '../types/models'

/**
 * Lưu token + thông tin người dùng đang đăng nhập trong localStorage.
 * (MVP không dùng cookie HttpOnly vì API và UI tách cổng khi dev.)
 */
export const session = {
  getAccessToken(): string | null {
    return localStorage.getItem(STORAGE_KEYS.accessToken)
  },
  getRefreshToken(): string | null {
    return localStorage.getItem(STORAGE_KEYS.refreshToken)
  },
  setTokens(accessToken: string, refreshToken: string) {
    localStorage.setItem(STORAGE_KEYS.accessToken, accessToken)
    localStorage.setItem(STORAGE_KEYS.refreshToken, refreshToken)
  },
  getUser(): LoginResponse | null {
    const raw = localStorage.getItem(STORAGE_KEYS.currentUser)
    if (!raw) return null
    try {
      return JSON.parse(raw) as LoginResponse
    } catch {
      return null
    }
  },
  setUser(user: LoginResponse) {
    localStorage.setItem(STORAGE_KEYS.currentUser, JSON.stringify(user))
  },
  save(login: LoginResponse) {
    this.setTokens(login.accessToken, login.refreshToken)
    this.setUser(login)
  },
  clear() {
    localStorage.removeItem(STORAGE_KEYS.accessToken)
    localStorage.removeItem(STORAGE_KEYS.refreshToken)
    localStorage.removeItem(STORAGE_KEYS.currentUser)
  },
}
