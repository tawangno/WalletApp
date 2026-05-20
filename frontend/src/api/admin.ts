import client from './client'
import type { ApiResponse, AdminUser, AdminTransaction, PaginatedResult } from '@/types/api'

export interface AdminUserListQuery {
  page?: number
  pageSize?: number
  search?: string
}

export interface AdminTransactionQuery {
  page?: number
  pageSize?: number
  type?: string
  status?: string
  from?: string
  to?: string
  walletId?: string
}

export const adminApi = {
  getUsers: (query: AdminUserListQuery = {}) =>
    client.get<ApiResponse<PaginatedResult<AdminUser>>>('/api/admin/users', { params: query }),

  toggleUserStatus: (id: string) =>
    client.patch<ApiResponse<AdminUser>>(`/api/admin/users/${id}/toggle-status`),

  getAllTransactions: (query: AdminTransactionQuery = {}) =>
    client.get<ApiResponse<PaginatedResult<AdminTransaction>>>('/api/admin/transactions', { params: query }),
}
