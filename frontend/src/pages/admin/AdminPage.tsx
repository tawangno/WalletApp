import { useState } from 'react'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { adminApi } from '@/api/admin'
import { StatusBadge, TypeBadge } from '@/components/ui/Badge'
import { SkeletonBlock } from '@/components/ui/Spinner'
import { ErrorMessage } from '@/components/ui/Alert'

const PAGE_SIZE = 20

// ─── Users Tab ────────────────────────────────────────────────────────────────

function UsersTab() {
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const [searchInput, setSearchInput] = useState('')
  const [toggleError, setToggleError] = useState<string | null>(null)
  const queryClient = useQueryClient()

  const { data, isLoading, isError } = useQuery({
    queryKey: ['admin-users', { page, search }],
    queryFn: () => adminApi.getUsers({ page, pageSize: PAGE_SIZE, search: search || undefined }),
    placeholderData: (prev) => prev,
  })

  const toggleMutation = useMutation({
    mutationFn: (id: string) => adminApi.toggleUserStatus(id),
    onSuccess: () => {
      setToggleError(null)
      queryClient.invalidateQueries({ queryKey: ['admin-users'] })
    },
    onError: () => setToggleError('Failed to update user status. Please try again.'),
  })

  const result = data?.data.data
  const users = result?.items ?? []

  const handleSearch = (e: React.FormEvent<HTMLFormElement>) => {
    e.preventDefault()
    setSearch(searchInput)
    setPage(1)
  }

  return (
    <div className="space-y-4">
      {/* Search */}
      <form onSubmit={handleSearch} className="flex gap-2">
        <input
          type="text"
          placeholder="Search by name or email…"
          value={searchInput}
          onChange={(e) => setSearchInput(e.target.value)}
          className="flex-1 rounded-lg border border-gray-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none"
        />
        <button
          type="submit"
          className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700"
        >
          Search
        </button>
        {search && (
          <button
            type="button"
            onClick={() => { setSearch(''); setSearchInput(''); setPage(1) }}
            className="rounded-lg border border-gray-300 px-3 py-2 text-sm text-gray-600 hover:bg-gray-50"
          >
            Clear
          </button>
        )}
      </form>

      {toggleError && (
        <div className="rounded-xl bg-red-50 px-4 py-3 text-sm text-red-600">{toggleError}</div>
      )}

      {/* Table */}
      <div className="overflow-hidden rounded-2xl bg-white shadow-sm">
        {isLoading ? (
          <div className="space-y-3 p-6">
            {Array.from({ length: 5 }).map((_, i) => <SkeletonBlock key={i} className="h-14" />)}
          </div>
        ) : isError ? (
          <div className="p-6"><ErrorMessage message="Could not load users. Please try again." /></div>
        ) : users.length === 0 ? (
          <div className="py-16 text-center text-sm text-gray-400">No users found.</div>
        ) : (
          <>
            {/* Desktop table */}
            <div className="hidden overflow-x-auto sm:block">
              <table className="w-full text-sm">
                <thead className="border-b bg-gray-50 text-left text-xs font-medium uppercase tracking-wider text-gray-500">
                  <tr>
                    <th className="px-6 py-3">User</th>
                    <th className="px-6 py-3">Role</th>
                    <th className="px-6 py-3">Balance</th>
                    <th className="px-6 py-3">Status</th>
                    <th className="px-6 py-3">Joined</th>
                    <th className="px-6 py-3">Action</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-gray-50">
                  {users.map((u) => (
                    <tr key={u.id} className="hover:bg-gray-50">
                      <td className="px-6 py-4">
                        <div className="font-medium text-gray-900">{u.firstName} {u.lastName}</div>
                        <div className="text-xs text-gray-400">{u.email}</div>
                      </td>
                      <td className="px-6 py-4">
                        <span className={`inline-flex items-center rounded-full px-2 py-0.5 text-xs font-medium ${
                          u.role === 'Admin' ? 'bg-purple-100 text-purple-700' : 'bg-gray-100 text-gray-600'
                        }`}>
                          {u.role}
                        </span>
                      </td>
                      <td className="whitespace-nowrap px-6 py-4 font-medium text-gray-900">
                        {u.walletBalance !== undefined && u.walletBalance !== null
                          ? `${u.walletBalance.toLocaleString('th-TH', { minimumFractionDigits: 2, maximumFractionDigits: 4 })} ${u.walletCurrency}`
                          : '—'}
                      </td>
                      <td className="px-6 py-4">
                        <span className={`inline-flex items-center rounded-full px-2 py-0.5 text-xs font-medium ${
                          u.isActive ? 'bg-green-100 text-green-700' : 'bg-red-100 text-red-600'
                        }`}>
                          {u.isActive ? 'Active' : 'Disabled'}
                        </span>
                      </td>
                      <td className="whitespace-nowrap px-6 py-4 text-gray-500">
                        {new Date(u.createdAt).toLocaleDateString('th-TH')}
                      </td>
                      <td className="px-6 py-4">
                        <button
                          onClick={() => toggleMutation.mutate(u.id)}
                          disabled={toggleMutation.isPending}
                          className={`rounded-md px-3 py-1 text-xs font-medium transition-colors disabled:opacity-50 ${
                            u.isActive
                              ? 'border border-red-200 text-red-600 hover:bg-red-50'
                              : 'border border-green-200 text-green-600 hover:bg-green-50'
                          }`}
                        >
                          {u.isActive ? 'Disable' : 'Enable'}
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            {/* Mobile cards */}
            <ul className="divide-y divide-gray-50 sm:hidden">
              {users.map((u) => (
                <li key={u.id} className="px-4 py-4">
                  <div className="flex items-start justify-between gap-2">
                    <div className="space-y-1">
                      <p className="font-medium text-gray-900">{u.firstName} {u.lastName}</p>
                      <p className="text-xs text-gray-400">{u.email}</p>
                      <div className="flex flex-wrap gap-1.5">
                        <span className={`inline-flex items-center rounded-full px-2 py-0.5 text-xs font-medium ${
                          u.role === 'Admin' ? 'bg-purple-100 text-purple-700' : 'bg-gray-100 text-gray-600'
                        }`}>{u.role}</span>
                        <span className={`inline-flex items-center rounded-full px-2 py-0.5 text-xs font-medium ${
                          u.isActive ? 'bg-green-100 text-green-700' : 'bg-red-100 text-red-600'
                        }`}>{u.isActive ? 'Active' : 'Disabled'}</span>
                      </div>
                      {u.walletBalance !== undefined && u.walletBalance !== null && (
                        <p className="text-xs text-gray-500">
                          Balance: {u.walletBalance.toLocaleString('th-TH', { minimumFractionDigits: 2, maximumFractionDigits: 4 })} {u.walletCurrency}
                        </p>
                      )}
                    </div>
                    <button
                      onClick={() => toggleMutation.mutate(u.id)}
                      disabled={toggleMutation.isPending}
                      className={`shrink-0 rounded-md px-3 py-1 text-xs font-medium transition-colors disabled:opacity-50 ${
                        u.isActive
                          ? 'border border-red-200 text-red-600 hover:bg-red-50'
                          : 'border border-green-200 text-green-600 hover:bg-green-50'
                      }`}
                    >
                      {u.isActive ? 'Disable' : 'Enable'}
                    </button>
                  </div>
                </li>
              ))}
            </ul>
          </>
        )}
      </div>

      {/* Pagination */}
      {result && result.totalPages > 1 && (
        <div className="flex flex-col items-center gap-3 text-sm sm:flex-row sm:justify-between">
          <span className="text-gray-500">
            {(page - 1) * PAGE_SIZE + 1}–{Math.min(page * PAGE_SIZE, result.totalCount)} of {result.totalCount} users
          </span>
          <div className="flex items-center gap-2">
            <button
              onClick={() => setPage((p) => p - 1)}
              disabled={!result.hasPrev}
              className="rounded-lg border border-gray-300 px-3 py-1.5 text-gray-600 hover:bg-gray-50 disabled:opacity-40"
            >
              Previous
            </button>
            <span className="px-2 text-gray-700">{page} / {result.totalPages}</span>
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

// ─── Transactions Tab ──────────────────────────────────────────────────────────

function TransactionsTab() {
  const [page, setPage] = useState(1)
  const [type, setType] = useState('')
  const [status, setStatus] = useState('')
  const [from, setFrom] = useState('')
  const [to, setTo] = useState('')

  const { data, isLoading, isFetching, isError } = useQuery({
    queryKey: ['admin-transactions', { page, type, status, from, to }],
    queryFn: () =>
      adminApi.getAllTransactions({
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

  const selectCls = 'w-full rounded-lg border border-gray-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none'

  const handleFilterChange = () => setPage(1)

  return (
    <div className="space-y-4">
      {/* Filters */}
      <div className="rounded-2xl bg-white p-4 shadow-sm">
        <div className="grid grid-cols-2 gap-3 sm:flex sm:flex-wrap sm:items-end sm:gap-3">
          <div>
            <label className="mb-1 block text-xs font-medium text-gray-500">Type</label>
            <select value={type} onChange={(e) => { setType(e.target.value); handleFilterChange() }} className={selectCls}>
              <option value="">All types</option>
              <option value="Deposit">Deposit</option>
              <option value="Withdrawal">Withdrawal</option>
              <option value="Transfer">Transfer</option>
            </select>
          </div>
          <div>
            <label className="mb-1 block text-xs font-medium text-gray-500">Status</label>
            <select value={status} onChange={(e) => { setStatus(e.target.value); handleFilterChange() }} className={selectCls}>
              <option value="">All statuses</option>
              <option value="Completed">Completed</option>
              <option value="Pending">Pending</option>
              <option value="Failed">Failed</option>
            </select>
          </div>
          <div>
            <label className="mb-1 block text-xs font-medium text-gray-500">From</label>
            <input type="date" value={from} onChange={(e) => { setFrom(e.target.value); handleFilterChange() }} className={selectCls} />
          </div>
          <div>
            <label className="mb-1 block text-xs font-medium text-gray-500">To</label>
            <input type="date" value={to} onChange={(e) => { setTo(e.target.value); handleFilterChange() }} className={selectCls} />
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
            {Array.from({ length: 5 }).map((_, i) => <SkeletonBlock key={i} className="h-12" />)}
          </div>
        ) : isError ? (
          <div className="p-6"><ErrorMessage message="Could not load transactions. Please try again." /></div>
        ) : transactions.length === 0 ? (
          <div className="py-16 text-center text-sm text-gray-400">No transactions found.</div>
        ) : (
          <div className={isFetching ? 'opacity-60 transition-opacity' : ''}>
            {/* Desktop table */}
            <div className="hidden overflow-x-auto sm:block">
              <table className="w-full text-sm">
                <thead className="border-b bg-gray-50 text-left text-xs font-medium uppercase tracking-wider text-gray-500">
                  <tr>
                    <th className="px-6 py-3">Date</th>
                    <th className="px-6 py-3">User</th>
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
                      <td className="px-6 py-4 text-gray-700">{tx.sourceUserEmail}</td>
                      <td className="px-6 py-4"><TypeBadge type={tx.type} /></td>
                      <td className="whitespace-nowrap px-6 py-4">
                        <span className={`font-semibold ${tx.type === 'Deposit' ? 'text-green-600' : tx.type === 'Withdrawal' ? 'text-red-600' : 'text-gray-900'}`}>
                          {tx.type === 'Deposit' ? '+' : tx.type === 'Withdrawal' ? '-' : ''}
                          {tx.amount.toLocaleString('th-TH', { minimumFractionDigits: 2, maximumFractionDigits: 4 })} {tx.currency}
                        </span>
                      </td>
                      <td className="px-6 py-4"><StatusBadge status={tx.status} /></td>
                      <td className="max-w-[200px] truncate px-6 py-4 text-gray-400">
                        {tx.description ?? '—'}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            {/* Mobile cards */}
            <ul className="divide-y divide-gray-50 sm:hidden">
              {transactions.map((tx) => (
                <li key={tx.id} className="px-4 py-4">
                  <div className="flex items-start justify-between gap-2">
                    <div className="space-y-1">
                      <div className="flex flex-wrap items-center gap-1.5">
                        <TypeBadge type={tx.type} />
                        <StatusBadge status={tx.status} />
                      </div>
                      <p className="text-xs text-gray-500">{tx.sourceUserEmail}</p>
                      <p className="text-xs text-gray-400">{new Date(tx.createdAt).toLocaleString('th-TH')}</p>
                      {tx.description && <p className="text-xs text-gray-500">{tx.description}</p>}
                    </div>
                    <span className={`whitespace-nowrap text-sm font-semibold ${tx.type === 'Deposit' ? 'text-green-600' : tx.type === 'Withdrawal' ? 'text-red-600' : 'text-gray-900'}`}>
                      {tx.type === 'Deposit' ? '+' : tx.type === 'Withdrawal' ? '-' : ''}
                      {tx.amount.toLocaleString('th-TH', { minimumFractionDigits: 2, maximumFractionDigits: 4 })} {tx.currency}
                    </span>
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
            {(page - 1) * PAGE_SIZE + 1}–{Math.min(page * PAGE_SIZE, result.totalCount)} of {result.totalCount} transactions
          </span>
          <div className="flex items-center gap-2">
            <button
              onClick={() => setPage((p) => p - 1)}
              disabled={!result.hasPrev}
              className="rounded-lg border border-gray-300 px-3 py-1.5 text-gray-600 hover:bg-gray-50 disabled:opacity-40"
            >
              Previous
            </button>
            <span className="px-2 text-gray-700">{page} / {result.totalPages}</span>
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

// ─── Main AdminPage ────────────────────────────────────────────────────────────

type Tab = 'users' | 'transactions'

export default function AdminPage() {
  const [activeTab, setActiveTab] = useState<Tab>('users')

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-gray-900">Admin Panel</h1>
        <p className="mt-1 text-sm text-gray-500">Manage users and monitor system-wide transactions.</p>
      </div>

      {/* Tabs */}
      <div className="border-b border-gray-200">
        <nav className="-mb-px flex gap-6">
          {(['users', 'transactions'] as Tab[]).map((tab) => (
            <button
              key={tab}
              onClick={() => setActiveTab(tab)}
              className={`border-b-2 pb-3 text-sm font-medium capitalize transition-colors ${
                activeTab === tab
                  ? 'border-blue-600 text-blue-600'
                  : 'border-transparent text-gray-500 hover:text-gray-700'
              }`}
            >
              {tab}
            </button>
          ))}
        </nav>
      </div>

      {activeTab === 'users' ? <UsersTab /> : <TransactionsTab />}
    </div>
  )
}
