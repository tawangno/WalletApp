import client from './client'
import type { ApiResponse, Transaction, PaginatedResult } from '@/types/api'

export interface TransactionListQuery {
  page?: number
  pageSize?: number
  type?: string
  status?: string
  from?: string
  to?: string
}

export const transactionApi = {
  getHistory: (query: TransactionListQuery = {}) =>
    client.get<ApiResponse<PaginatedResult<Transaction>>>('/api/transactions', { params: query }),

  getById: (id: string) =>
    client.get<ApiResponse<Transaction>>(`/api/transactions/${id}`),
}
