import client from './client'
import type { ApiResponse, AuthResponse } from '@/types/api'

export const authApi = {
  register: (data: { email: string; password: string; firstName: string; lastName: string }) =>
    client.post<ApiResponse<AuthResponse>>('/api/auth/register', data),

  login: (data: { email: string; password: string }) =>
    client.post<ApiResponse<AuthResponse>>('/api/auth/login', data),

  refresh: (refreshToken: string) =>
    client.post<ApiResponse<AuthResponse>>('/api/auth/refresh', { refreshToken }),

  logout: (refreshToken: string) =>
    client.post<ApiResponse<object>>('/api/auth/logout', { refreshToken }),
}
