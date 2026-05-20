export interface ApiResponse<T> {
  success: boolean
  data?: T
  error?: string
  correlationId?: string
}

export interface User {
  id: string
  email: string
  firstName: string
  lastName: string
  role: 'User' | 'Admin'
  isActive: boolean
  createdAt: string
}

export interface Wallet {
  id: string
  balance: number
  currency: string
  isActive: boolean
  createdAt: string
}

export interface Transaction {
  id: string
  sourceWalletId: string
  destinationWalletId?: string
  type: 'Deposit' | 'Withdrawal' | 'Transfer'
  status: 'Pending' | 'Completed' | 'Failed'
  amount: number
  currency: string
  description?: string
  createdAt: string
}

export interface PaginatedResult<T> {
  items: T[]
  totalCount: number
  page: number
  pageSize: number
  totalPages: number
  hasNext: boolean
  hasPrev: boolean
}

export interface AdminUser {
  id: string
  email: string
  firstName: string
  lastName: string
  role: 'User' | 'Admin'
  isActive: boolean
  walletId?: string
  walletBalance?: number
  walletCurrency?: string
  createdAt: string
}

export interface AdminTransaction {
  id: string
  sourceUserEmail: string
  sourceWalletId: string
  destinationWalletId?: string
  type: 'Deposit' | 'Withdrawal' | 'Transfer'
  status: 'Pending' | 'Completed' | 'Failed'
  amount: number
  currency: string
  description?: string
  createdAt: string
}

export interface AuthTokens {
  accessToken: string
  expiresIn: number
}

export interface AuthResponse {
  accessToken: string
  refreshToken: string
  accessTokenExpiry: string
  user: Pick<User, 'id' | 'email' | 'firstName' | 'lastName' | 'role'>
}
