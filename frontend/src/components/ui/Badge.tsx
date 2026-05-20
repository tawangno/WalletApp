import type { Transaction } from '@/types/api'

const statusStyles: Record<Transaction['status'], string> = {
  Completed: 'bg-green-100 text-green-700',
  Pending: 'bg-yellow-100 text-yellow-700',
  Failed: 'bg-red-100 text-red-700',
}

const typeStyles: Record<Transaction['type'], string> = {
  Deposit: 'bg-green-50 text-green-600',
  Withdrawal: 'bg-orange-50 text-orange-600',
  Transfer: 'bg-blue-50 text-blue-600',
}

export function StatusBadge({ status }: { status: Transaction['status'] }) {
  return (
    <span className={`inline-flex items-center rounded-full px-2 py-0.5 text-xs font-medium ${statusStyles[status]}`}>
      {status}
    </span>
  )
}

export function TypeBadge({ type }: { type: Transaction['type'] }) {
  return (
    <span className={`inline-flex items-center rounded-md px-2 py-0.5 text-xs font-medium ${typeStyles[type]}`}>
      {type}
    </span>
  )
}
