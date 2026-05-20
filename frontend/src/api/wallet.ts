import client from './client'
import type { ApiResponse, Wallet, Transaction } from '@/types/api'

export interface DepositRequest {
  amount: number
  description?: string
}

export interface WithdrawRequest {
  amount: number
  description?: string
}

export interface TransferRequest {
  destinationWalletId: string
  amount: number
  description?: string
}

export const walletApi = {
  getMyWallet: () =>
    client.get<ApiResponse<Wallet>>('/api/wallets/me'),

  deposit: (data: DepositRequest, idempotencyKey?: string) =>
    client.post<ApiResponse<Transaction>>('/api/wallets/deposit', data, {
      headers: idempotencyKey ? { 'X-Idempotency-Key': idempotencyKey } : undefined,
    }),

  withdraw: (data: WithdrawRequest, idempotencyKey?: string) =>
    client.post<ApiResponse<Transaction>>('/api/wallets/withdraw', data, {
      headers: idempotencyKey ? { 'X-Idempotency-Key': idempotencyKey } : undefined,
    }),

  transfer: (data: TransferRequest, idempotencyKey?: string) =>
    client.post<ApiResponse<Transaction>>('/api/wallets/transfer', data, {
      headers: idempotencyKey ? { 'X-Idempotency-Key': idempotencyKey } : undefined,
    }),
}
