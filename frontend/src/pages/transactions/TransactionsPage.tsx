import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { transactionApi } from '@/api/transactions'
import { walletApi } from '@/api/wallet'
import { StatusBadge, TypeBadge } from '@/components/ui/Badge'
import { SkeletonBlock } from '@/components/ui/Spinner'
import { ErrorMessage } from '@/components/ui/Alert'
import type { Transaction } from '@/types/api'

function AmountDisplay({ tx, walletId }: { tx: Transaction; walletId?: string }) {
  const isIncoming =
    tx.type === 'Deposit' ||
    (tx.type === 'Transfer' && tx.destinationWalletId === walletId)
  const isOutgoing =
    tx.type === 'Withdrawal' ||
    (tx.type === 'Transfer' && tx.sourceWalletId === walletId)

  const colorCls = isIncoming
    ? 'text-green-600'
    : isOutgoing
      ? 'text-red-600'
      : 'text-gray-900'
  const sign = isIncoming ? '+' : isOutgoing ? '-' : ''

  return (
    <span className={`font-semibold ${colorCls}`}>
      {sign}{tx.amount.toLocaleString('th-TH', { minimumFractionDigits: 2, maximumFractionDigits: 4 })} {tx.currency}
    </span>
  )
}

const PAGE_SIZE = 15

export default function TransactionsPage() {
  const [page, setPage] = useState(1)
  const [type, setType] = useState('')
  const [status, setStatus] = useState('')
  const [from, setFrom] = useState('')
  const [to, setTo] = useState('')

  const { data: walletRes } = useQuery({
    queryKey: ['wallet'],
    queryFn: () => walletApi.getMyWallet(),
  })
  const walletId = walletRes?.data.data?.id

  const { data, isLoading, isFetching, isError } = useQuery({
    queryKey: ['transactions', { page, type, status, from, to }],
    queryFn: () =>
      transactionApi.getHistory({
        page,
        pageSize: PAGE_SIZE,
        type: type || undefined,
        status: status || undefined,
        from: from || undefined,
        to: to || undefined,
      }),
    placeholderData: (prev) => prev,
  })

  const result = data?.data.data
  const transactions = result?.items ?? []

  const handleFilterChange = () => setPage(1)

  const selectCls =
    'w-full rounded-lg border border-gray-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none'

  return (
    <div className="space-y-6">
      <h1 className="text-2xl font-bold text-gray-900">Transactions</h1>

      {/* Filters */}
      <div className="rounded-2xl bg-white p-4 shadow-sm">
        <div className="grid grid-cols-2 gap-3 sm:flex sm:flex-wrap sm:items-end sm:gap-3">
          <div className="col-span-1">
            <label className="mb-1 block text-xs font-medium text-gray-500">Type</label>
            <select
              value={type}
              onChange={(e) => { setType(e.target.value); handleFilterChange() }}
              className={selectCls}
            >
              <option value="">All types</option>
              <option value="Deposit">Deposit</option>
              <option value="Withdrawal">Withdrawal</option>
              <option value="Transfer">Transfer</option>
            </select>
          </div>
          <div className="col-span-1">
            <label className="mb-1 block text-xs font-medium text-gray-500">Status</label>
            <select
              value={status}
              onChange={(e) => { setStatus(e.target.value); handleFilterChange() }}
              className={selectCls}
            >
              <option value="">All statuses</option>
              <option value="Completed">Completed</option>
              <option value="Pending">Pending</option>
              <option value="Failed">Failed</option>
            </select>
          </div>
          <div className="col-span-1">
            <label className="mb-1 block text-xs font-medium text-gray-500">From</label>
            <input
              type="date"
              value={from}
              onChange={(e) => { setFrom(e.target.value); handleFilterChange() }}
              className={selectCls}
            />
          </div>
          <div className="col-span-1">
            <label className="mb-1 block text-xs font-medium text-gray-500">To</label>
            <input
              type="date"
              value={to}
              onChange={(e) => { setTo(e.target.value); handleFilterChange() }}
              className={selectCls}
            />
          </div>
          {(type || status || from || to) && (
            <div className="col-span-2 sm:col-span-1">
              <button
                onClick={() => { setType(''); setStatus(''); setFrom(''); setTo(''); setPage(1) }}
                className="w-full rounded-lg border border-gray-300 px-3 py-2 text-sm text-gray-600 hover:bg-gray-50 sm:w-auto"
              >
                Clear filters
              </button>
            </div>
          )}
        </div>
      </div>

      {/* Table */}
      <div className="overflow-hidden rounded-2xl bg-white shadow-sm">
        {isLoading ? (
          <div className="space-y-3 p-6">
            {Array.from({ length: 5 }).map((_, i) => (
              <SkeletonBlock key={i} className="h-12" />
            ))}
          </div>
        ) : isError ? (
          <div className="p-6">
            <ErrorMessage message="Could not load transactions. Please try again." />
          </div>
        ) : transactions.length === 0 ? (
          <div className="py-16 text-center text-sm text-gray-400">No transactions found.</div>
        ) : (
          <div className={isFetching ? 'opacity-60 transition-opacity' : ''}>
            {/* Desktop table */}
            <div className="hidden sm:block">
              <table className="w-full text-sm">
                <thead className="border-b bg-gray-50 text-left text-xs font-medium uppercase tracking-wider text-gray-500">
                  <tr>
                    <th className="px-6 py-3">Date</th>
                    <th className="px-6 py-3">Type</th>
                    <th className="px-6 py-3">Amount</th>
                    <th className="px-6 py-3">Status</th>
                    <th className="px-6 py-3">Description</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-gray-50">
                  {transactions.map((tx) => (
                    <tr key={tx.id} className="hover:bg-gray-50">
                      <td className="whitespace-nowrap px-6 py-4 text-gray-500">
                        {new Date(tx.createdAt).toLocaleString('th-TH')}
                      </td>
                      <td className="px-6 py-4">
                        <TypeBadge type={tx.type} />
                      </td>
                      <td className="whitespace-nowrap px-6 py-4">
                        <AmountDisplay tx={tx} walletId={walletId} />
                      </td>
                      <td className="px-6 py-4">
                        <StatusBadge status={tx.status} />
                      </td>
                      <td className="max-w-[200px] truncate px-6 py-4 text-gray-400">
                        {tx.description ?? '—'}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            {/* Mobile card list */}
            <ul className="divide-y divide-gray-50 sm:hidden">
              {transactions.map((tx) => (
                <li key={tx.id} className="px-4 py-4">
                  <div className="flex items-start justify-between gap-2">
                    <div className="space-y-1">
                      <div className="flex flex-wrap items-center gap-1.5">
                        <TypeBadge type={tx.type} />
                        <StatusBadge status={tx.status} />
                      </div>
                      <p className="text-xs text-gray-400">
                        {new Date(tx.createdAt).toLocaleString('th-TH')}
                      </p>
                      {tx.description && (
                        <p className="text-xs text-gray-500">{tx.description}</p>
                      )}
                    </div>
                    <AmountDisplay tx={tx} walletId={walletId} />
                  </div>
                </li>
              ))}
            </ul>
          </div>
        )}
      </div>

      {/* Pagination */}
      {result && result.totalPages > 1 && (
        <div className="flex flex-col items-center gap-3 text-sm sm:flex-row sm:justify-between">
          <span className="text-gray-500">
            {(page - 1) * PAGE_SIZE + 1}–{Math.min(page * PAGE_SIZE, result.totalCount)} of{' '}
            {result.totalCount} transactions
          </span>
          <div className="flex items-center gap-2">
            <button
              onClick={() => setPage((p) => p - 1)}
              disabled={!result.hasPrev}
              className="rounded-lg border border-gray-300 px-3 py-1.5 text-gray-600 hover:bg-gray-50 disabled:opacity-40"
            >
              Previous
            </button>
            <span className="px-2 text-gray-700">
              {page} / {result.totalPages}
            </span>
            <button
              onClick={() => setPage((p) => p + 1)}
              disabled={!result.hasNext}
              className="rounded-lg border border-gray-300 px-3 py-1.5 text-gray-600 hover:bg-gray-50 disabled:opacity-40"
            >
              Next
            </button>
          </div>
        </div>
      )}
    </div>
  )
}
