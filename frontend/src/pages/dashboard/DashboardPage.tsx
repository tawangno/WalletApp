import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { walletApi } from '@/api/wallet'
import { transactionApi } from '@/api/transactions'
import { useAuthStore } from '@/store/authStore'
import { StatusBadge, TypeBadge } from '@/components/ui/Badge'
import { SkeletonBlock } from '@/components/ui/Spinner'
import { ErrorMessage } from '@/components/ui/Alert'
import type { Transaction } from '@/types/api'

function AmountDisplay({ tx, walletId }: { tx: Transaction; walletId: string }) {
  const isIncoming =
    tx.type === 'Deposit' ||
    (tx.type === 'Transfer' && tx.destinationWalletId === walletId)
  return (
    <span className={`font-semibold ${isIncoming ? 'text-green-600' : 'text-red-600'}`}>
      {isIncoming ? '+' : '-'}
      {tx.amount.toLocaleString('th-TH', { minimumFractionDigits: 2, maximumFractionDigits: 4 })} {tx.currency}
    </span>
  )
}

export default function DashboardPage() {
  const { user } = useAuthStore()

  const {
    data: walletRes,
    isLoading: walletLoading,
    isError: walletError,
  } = useQuery({
    queryKey: ['wallet'],
    queryFn: () => walletApi.getMyWallet(),
  })

  const {
    data: txRes,
    isLoading: txLoading,
    isError: txError,
  } = useQuery({
    queryKey: ['transactions', { page: 1, pageSize: 5 }],
    queryFn: () => transactionApi.getHistory({ page: 1, pageSize: 5 }),
  })

  const wallet = walletRes?.data.data
  const transactions = txRes?.data.data?.items ?? []

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-gray-900">
          Welcome, {user?.firstName}
        </h1>
        <p className="text-sm text-gray-500">Here's your financial overview</p>
      </div>

      {/* Wallet Summary */}
      <div className="rounded-2xl bg-gradient-to-r from-blue-600 to-blue-700 p-6 text-white shadow-lg">
        {walletLoading ? (
          <SkeletonBlock className="h-16 bg-blue-500" />
        ) : walletError ? (
          <p className="text-blue-200">Could not load wallet. Please refresh.</p>
        ) : wallet ? (
          <div className="space-y-1">
            <p className="text-sm font-medium text-blue-100">Available Balance</p>
            <p className="text-4xl font-bold">
              {wallet.balance.toLocaleString('th-TH', { minimumFractionDigits: 2, maximumFractionDigits: 4 })}
              <span className="ml-2 text-xl font-normal text-blue-200">{wallet.currency}</span>
            </p>
            <p className="mt-2 text-xs text-blue-200">Wallet ID: {wallet.id}</p>
          </div>
        ) : null}
      </div>

      {/* Quick Actions */}
      <div className="grid grid-cols-3 gap-3 sm:gap-4">
        {[
          { label: 'Deposit', path: '/wallet?action=deposit', color: 'bg-green-50 text-green-700 hover:bg-green-100' },
          { label: 'Withdraw', path: '/wallet?action=withdraw', color: 'bg-orange-50 text-orange-700 hover:bg-orange-100' },
          { label: 'Transfer', path: '/wallet?action=transfer', color: 'bg-blue-50 text-blue-700 hover:bg-blue-100' },
        ].map((action) => (
          <Link
            key={action.label}
            to={action.path}
            className={`rounded-xl px-4 py-4 text-center text-sm font-semibold transition-colors ${action.color}`}
          >
            {action.label}
          </Link>
        ))}
      </div>

      {/* Recent Transactions */}
      <div className="rounded-2xl bg-white shadow-sm">
        <div className="flex items-center justify-between border-b px-6 py-4">
          <h2 className="font-semibold text-gray-900">Recent Transactions</h2>
          <Link to="/transactions" className="text-sm text-blue-600 hover:underline">
            View all
          </Link>
        </div>

        {txLoading ? (
          <div className="space-y-3 p-6">
            {Array.from({ length: 3 }).map((_, i) => (
              <SkeletonBlock key={i} className="h-10" />
            ))}
          </div>
        ) : txError ? (
          <div className="p-6">
            <ErrorMessage message="Could not load transactions. Please refresh." />
          </div>
        ) : transactions.length === 0 ? (
          <div className="py-12 text-center text-sm text-gray-400">
            No transactions yet. Start by making a deposit.
          </div>
        ) : (
          <ul className="divide-y divide-gray-50">
            {transactions.map((tx) => (
              <li key={tx.id} className="flex items-center justify-between gap-4 px-6 py-4">
                <div className="min-w-0 space-y-0.5">
                  <div className="flex items-center gap-2">
                    <TypeBadge type={tx.type} />
                    <StatusBadge status={tx.status} />
                  </div>
                  <p className="truncate text-xs text-gray-400">
                    {new Date(tx.createdAt).toLocaleString('th-TH')}
                    {tx.description && ` · ${tx.description}`}
                  </p>
                </div>
                {wallet && <AmountDisplay tx={tx} walletId={wallet.id} />}
              </li>
            ))}
          </ul>
        )}
      </div>
    </div>
  )
}
