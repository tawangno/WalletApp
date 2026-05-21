import axios from 'axios'
import { create } from 'zustand'
import type { ApiResponse, AuthResponse, User } from '@/types/api'
import { tokenStore } from '@/api/client'

const REFRESH_TOKEN_KEY = 'wallet_rt'
const BASE_URL = import.meta.env.VITE_API_URL || 'http://localhost:8080'

interface AuthState {
  user: User | null
  isAuthenticated: boolean
  isInitializing: boolean
  setAuth: (user: Pick<User, 'id' | 'email' | 'firstName' | 'lastName' | 'role'>, accessToken: string, refreshToken: string) => void
  logout: () => void
  getRefreshToken: () => string | null
  restoreSession: () => Promise<void>
}

export const useAuthStore = create<AuthState>(() => ({
  user: null,
  isAuthenticated: false,
  isInitializing: true,
  setAuth: (user, accessToken, refreshToken) => {
    tokenStore.set(accessToken)
    localStorage.setItem(REFRESH_TOKEN_KEY, refreshToken)
    useAuthStore.setState({ user: user as User, isAuthenticated: true })
  },
  logout: () => {
    tokenStore.clear()
    localStorage.removeItem(REFRESH_TOKEN_KEY)
    useAuthStore.setState({ user: null, isAuthenticated: false })
  },
  getRefreshToken: () => localStorage.getItem(REFRESH_TOKEN_KEY),
  restoreSession: async () => {
    const rt = localStorage.getItem(REFRESH_TOKEN_KEY)
    if (!rt) {
      useAuthStore.setState({ isInitializing: false })
      return
    }
    try {
      const { data } = await axios.post<ApiResponse<AuthResponse>>(
        `${BASE_URL}/api/auth/refresh`,
        { refreshToken: rt },
      )
      const { accessToken, refreshToken: newRt, user } = data.data!
      tokenStore.set(accessToken)
      localStorage.setItem(REFRESH_TOKEN_KEY, newRt)
      useAuthStore.setState({ user: user as User, isAuthenticated: true, isInitializing: false })
    } catch {
      localStorage.removeItem(REFRESH_TOKEN_KEY)
      useAuthStore.setState({ isInitializing: false })
    }
  },
}))
