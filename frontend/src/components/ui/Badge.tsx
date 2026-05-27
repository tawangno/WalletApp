import type { Transaction } from '@/types/api'

const TYPE_NAMES: Record<string | number, Transaction['type']> = {
  0: 'Deposit', 1: 'Withdrawal', 2: 'Transfer',
  Deposit: 'Deposit', Withdrawal: 'Withdrawal', Transfer: 'Transfer',
}

const STATUS_NAMES: Record<string | number, Transaction['status']> = {
  0: 'Pending', 1: 'Completed', 2: 'Failed',
  Pending: 'Pending', Completed: 'Completed', Failed: 'Failed',
}

const typeStyles: Record<Transaction['type'], string> = {
  Deposit: 'bg-green-50 text-green-600',
  Withdrawal: 'bg-orange-50 text-orange-600',
  Transfer: 'bg-blue-50 text-blue-600',
}

const statusStyles: Record<Transaction['status'], string> = {
  Completed: 'bg-green-100 text-green-700',
  Pending: 'bg-yellow-100 text-yellow-700',
  Failed: 'bg-red-100 text-red-700',
}

export function TypeBadge({ type }: { type: Transaction['type'] }) {
  const resolved = TYPE_NAMES[type as string] ?? type
  return (
    <span className={`inline-flex items-center rounded-md px-2 py-0.5 text-xs font-medium ${typeStyles[resolved] ?? 'bg-gray-100 text-gray-600'}`}>
      {resolved}
    </span>
  )
}

export function StatusBadge({ status }: { status: Transaction['status'] }) {
  const resolved = STATUS_NAMES[status as string] ?? status
  return (
    <span className={`inline-flex items-center rounded-full px-2 py-0.5 text-xs font-medium ${statusStyles[resolved] ?? 'bg-gray-100 text-gray-600'}`}>
      {resolved}
    </span>
  )
}
