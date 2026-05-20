import { create } from 'zustand'
import type { User } from '@/types/api'
import { tokenStore } from '@/api/client'

const REFRESH_TOKEN_KEY = 'wallet_rt'

interface AuthState {
  user: User | null
  isAuthenticated: boolean
  setAuth: (user: Pick<User, 'id' | 'email' | 'firstName' | 'lastName' | 'role'>, accessToken: string, refreshToken: string) => void
  logout: () => void
  getRefreshToken: () => string | null
}

export const useAuthStore = create<AuthState>(() => ({
  user: null,
  isAuthenticated: false,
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
}))
