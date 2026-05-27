import { useState, useMemo } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { useSearchParams } from 'react-router-dom'
import { walletApi } from '@/api/wallet'
import { SkeletonBlock } from '@/components/ui/Spinner'
import { ErrorMessage, SuccessMessage } from '@/components/ui/Alert'

// ─── Schemas ──────────────────────────────────────────────────────────────────

const amountSchema = z
  .number({ error: 'Amount must be a number' })
  .min(0.0001, 'Amount must be at least 0.0001')
  .max(1_000_000, 'Amount cannot exceed 1,000,000')
  .refine(
    (v) => Number.isFinite(v) && Math.round(v * 10_000) === v * 10_000,
    'Amount cannot have more than 4 decimal places',
  )

const depositSchema = z.object({
  amount: amountSchema,
  description: z.string().max(500).optional(),
})

const withdrawSchema = z.object({
  amount: amountSchema,
  description: z.string().max(500).optional(),
})

const transferSchema = z.object({
  destinationWalletId: z.string().uuid({ message: 'Must be a valid wallet ID' }),
  amount: amountSchema,
  description: z.string().max(500).optional(),
})

type DepositForm = z.infer<typeof depositSchema>
type WithdrawForm = z.infer<typeof withdrawSchema>
type TransferForm = z.infer<typeof transferSchema>

type Tab = 'deposit' | 'withdraw' | 'transfer'

// ─── Shared field component ───────────────────────────────────────────────────

const inputCls =
  'w-full rounded-lg border border-gray-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none'

function Field({
  label,
  error,
  children,
}: {
  label: string
  error?: string
  children: React.ReactNode
}) {
  return (
    <div>
      <label className="mb-1 block text-sm font-medium text-gray-700">{label}</label>
      {children}
      {error && <p className="mt-1 text-xs text-red-500">{error}</p>}
    </div>
  )
}

// ─── Sub-forms ────────────────────────────────────────────────────────────────

function DepositForm({ balance, currency }: { balance: number; currency: string }) {
  const qc = useQueryClient()
  const [success, setSuccess] = useState<string | null>(null)
  const [serverError, setServerError] = useState<string | null>(null)
  const [idempotencyKey, setIdempotencyKey] = useState(() => crypto.randomUUID())

  const { register, handleSubmit, reset, formState: { errors } } =
    useForm<DepositForm>({ resolver: zodResolver(depositSchema) })

  const mutation = useMutation({
    mutationFn: (data: DepositForm) =>
      walletApi.deposit({ amount: data.amount, description: data.description }, idempotencyKey),
    onSuccess: (res) => {
      qc.invalidateQueries({ queryKey: ['wallet'] })
      qc.invalidateQueries({ queryKey: ['transactions'] })
      const amount = res.data.data?.amount.toLocaleString('th-TH', { minimumFractionDigits: 2, maximumFractionDigits: 4 })
      setSuccess(`Deposited ${amount} ${currency} successfully.`)
      setServerError(null)
      setIdempotencyKey(crypto.randomUUID())
      reset()
    },
    onError: (err: { response?: { data?: { error?: string }; status?: number } }) => {
      const status = err.response?.status
      if (status === 409) {
        setServerError('A concurrent request was already processed. Please try again.')
      } else if (status === 429) {
        setServerError('Too many requests. Please wait a moment before trying again.')
      } else {
        setServerError(err.response?.data?.error ?? 'Deposit failed. Please try again.')
      }
      setSuccess(null)
    },
  })

  return (
    <form onSubmit={handleSubmit((d) => { setSuccess(null); setServerError(null); mutation.mutate(d) })} className="space-y-4">
      <p className="text-sm text-gray-500">
        Current balance:{' '}
        <span className="font-semibold text-gray-900">
          {balance.toLocaleString('th-TH', { minimumFractionDigits: 2, maximumFractionDigits: 4 })} {currency}
        </span>
      </p>
      <Field label="Amount" error={errors.amount?.message}>
        <input type="number" step="0.0001" {...register('amount', { valueAsNumber: true })} placeholder="0.0000" className={inputCls} />
      </Field>
      <Field label="Description (optional)" error={errors.description?.message}>
        <input type="text" {...register('description')} placeholder="e.g. Top up" className={inputCls} />
      </Field>
      {serverError && <ErrorMessage message={serverError} />}
      {success && <SuccessMessage message={success} />}
      <button
        type="submit"
        disabled={mutation.isPending}
        className="w-full rounded-lg bg-green-600 py-2.5 text-sm font-semibold text-white transition-colors hover:bg-green-700 disabled:opacity-50"
      >
        {mutation.isPending ? 'Processing…' : 'Deposit'}
      </button>
    </form>
  )
}

function WithdrawForm({ balance, currency }: { balance: number; currency: string }) {
  const qc = useQueryClient()
  const [success, setSuccess] = useState<string | null>(null)
  const [serverError, setServerError] = useState<string | null>(null)
  const [idempotencyKey, setIdempotencyKey] = useState(() => crypto.randomUUID())

  const schema = useMemo(
    () => withdrawSchema.refine((d) => d.amount <= balance, {
      message: `Amount cannot exceed available balance (${balance.toFixed(4)})`,
      path: ['amount'],
    }),
    [balance],
  )

  const { register, handleSubmit, reset, formState: { errors } } =
    useForm<WithdrawForm>({ resolver: zodResolver(schema) })

  const mutation = useMutation({
    mutationFn: (data: WithdrawForm) =>
      walletApi.withdraw({ amount: data.amount, description: data.description }, idempotencyKey),
    onSuccess: (res) => {
      qc.invalidateQueries({ queryKey: ['wallet'] })
      qc.invalidateQueries({ queryKey: ['transactions'] })
      const amount = res.data.data?.amount.toLocaleString('th-TH', { minimumFractionDigits: 2, maximumFractionDigits: 4 })
      setSuccess(`Withdrew ${amount} ${currency} successfully.`)
      setServerError(null)
      setIdempotencyKey(crypto.randomUUID())
      reset()
    },
    onError: (err: { response?: { data?: { error?: string }; status?: number } }) => {
      const status = err.response?.status
      if (status === 409) {
        setServerError('A concurrent request was already processed. Please try again.')
      } else if (status === 429) {
        setServerError('Too many requests. Please wait a moment before trying again.')
      } else {
        setServerError(err.response?.data?.error ?? 'Withdrawal failed. Please try again.')
      }
      setSuccess(null)
    },
  })

  return (
    <form onSubmit={handleSubmit((d) => { setSuccess(null); setServerError(null); mutation.mutate(d) })} className="space-y-4">
      <p className="text-sm text-gray-500">
        Available:{' '}
        <span className="font-semibold text-gray-900">
          {balance.toLocaleString('th-TH', { minimumFractionDigits: 2, maximumFractionDigits: 4 })} {currency}
        </span>
      </p>
      <Field label="Amount" error={errors.amount?.message}>
        <input type="number" step="0.0001" {...register('amount', { valueAsNumber: true })} placeholder="0.0000" className={inputCls} />
      </Field>
      <Field label="Description (optional)" error={errors.description?.message}>
        <input type="text" {...register('description')} placeholder="e.g. ATM withdrawal" className={inputCls} />
      </Field>
      {serverError && <ErrorMessage message={serverError} />}
      {success && <SuccessMessage message={success} />}
      <button
        type="submit"
        disabled={mutation.isPending}
        className="w-full rounded-lg bg-orange-500 py-2.5 text-sm font-semibold text-white transition-colors hover:bg-orange-600 disabled:opacity-50"
      >
        {mutation.isPending ? 'Processing…' : 'Withdraw'}
      </button>
    </form>
  )
}

function TransferForm({ balance, currency }: { balance: number; currency: string }) {
  const qc = useQueryClient()
  const [success, setSuccess] = useState<string | null>(null)
  const [serverError, setServerError] = useState<string | null>(null)
  const [idempotencyKey, setIdempotencyKey] = useState(() => crypto.randomUUID())

  const schema = useMemo(
    () => transferSchema.refine((d) => d.amount <= balance, {
      message: `Amount cannot exceed available balance (${balance.toFixed(4)})`,
      path: ['amount'],
    }),
    [balance],
  )

  const { register, handleSubmit, reset, formState: { errors } } =
    useForm<TransferForm>({ resolver: zodResolver(schema) })

  const mutation = useMutation({
    mutationFn: (data: TransferForm) => walletApi.transfer(data, idempotencyKey),
    onSuccess: (res) => {
      qc.invalidateQueries({ queryKey: ['wallet'] })
      qc.invalidateQueries({ queryKey: ['transactions'] })
      const amount = res.data.data?.amount.toLocaleString('th-TH', { minimumFractionDigits: 2, maximumFractionDigits: 4 })
      setSuccess(`Transferred ${amount} ${currency} successfully.`)
      setServerError(null)
      setIdempotencyKey(crypto.randomUUID())
      reset()
    },
    onError: (err: { response?: { data?: { error?: string }; status?: number } }) => {
      const status = err.response?.status
      if (status === 409) {
        setServerError('A concurrent request was already processed. Retry to get the result.')
      } else if (status === 429) {
        setServerError('Too many requests. Please wait a moment before trying again.')
      } else {
        setServerError(err.response?.data?.error ?? 'Transfer failed. Please try again.')
      }
      setSuccess(null)
    },
  })

  return (
    <form onSubmit={handleSubmit((d) => { setSuccess(null); setServerError(null); mutation.mutate(d) })} className="space-y-4">
      <p className="text-sm text-gray-500">
        Available:{' '}
        <span className="font-semibold text-gray-900">
          {balance.toLocaleString('th-TH', { minimumFractionDigits: 2, maximumFractionDigits: 4 })} {currency}
        </span>
      </p>
      <Field label="Destination Wallet ID" error={errors.destinationWalletId?.message}>
        <input
          type="text"
          {...register('destinationWalletId')}
          placeholder="xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx"
          className={inputCls}
        />
      </Field>
      <Field label="Amount" error={errors.amount?.message}>
        <input type="number" step="0.0001" {...register('amount', { valueAsNumber: true })} placeholder="0.0000" className={inputCls} />
      </Field>
      <Field label="Description (optional)" error={errors.description?.message}>
        <input type="text" {...register('description')} placeholder="e.g. Rent payment" className={inputCls} />
      </Field>
      {serverError && <ErrorMessage message={serverError} />}
      {success && <SuccessMessage message={success} />}
      <button
        type="submit"
        disabled={mutation.isPending}
        className="w-full rounded-lg bg-blue-600 py-2.5 text-sm font-semibold text-white transition-colors hover:bg-blue-700 disabled:opacity-50"
      >
        {mutation.isPending ? 'Processing…' : 'Transfer'}
      </button>
    </form>
  )
}

// ─── Main Page ────────────────────────────────────────────────────────────────

export default function WalletPage() {
  const [searchParams] = useSearchParams()
  const defaultTab = (searchParams.get('action') as Tab) ?? 'deposit'
  const [activeTab, setActiveTab] = useState<Tab>(defaultTab)

  const { data: walletRes, isLoading, isError } = useQuery({
    queryKey: ['wallet'],
    queryFn: () => walletApi.getMyWallet(),
  })

  const wallet = walletRes?.data.data

  const tabs: { id: Tab; label: string }[] = [
    { id: 'deposit', label: 'Deposit' },
    { id: 'withdraw', label: 'Withdraw' },
    { id: 'transfer', label: 'Transfer' },
  ]

  return (
    <div className="mx-auto max-w-lg space-y-6">
      <h1 className="text-2xl font-bold text-gray-900">Wallet</h1>

      <div className="rounded-2xl bg-gradient-to-r from-blue-600 to-blue-700 p-6 text-white shadow-lg">
        {isLoading ? (
          <SkeletonBlock className="h-14 bg-blue-500" />
        ) : isError ? (
          <p className="text-blue-200">Could not load wallet. Please refresh.</p>
        ) : wallet ? (
          <div>
            <p className="text-sm text-blue-100">Balance</p>
            <p className="text-3xl font-bold">
              {wallet.balance.toLocaleString('th-TH', { minimumFractionDigits: 2, maximumFractionDigits: 4 })}
              <span className="ml-2 text-lg font-normal text-blue-200">{wallet.currency}</span>
            </p>
          </div>
        ) : null}
      </div>

      <div className="rounded-2xl bg-white shadow-sm">
        <div className="flex border-b">
          {tabs.map((tab) => (
            <button
              key={tab.id}
              onClick={() => setActiveTab(tab.id)}
              className={`flex-1 py-3 text-sm font-medium transition-colors ${
                activeTab === tab.id
                  ? 'border-b-2 border-blue-600 text-blue-600'
                  : 'text-gray-500 hover:text-gray-700'
              }`}
            >
              {tab.label}
            </button>
          ))}
        </div>
        <div className="p-6">
          {isLoading ? (
            <div className="space-y-4 py-2">
              <SkeletonBlock className="h-10" />
              <SkeletonBlock className="h-10" />
              <SkeletonBlock className="h-10" />
            </div>
          ) : isError ? (
            <ErrorMessage message="Could not load wallet. Please refresh the page." />
          ) : wallet ? (
            activeTab === 'deposit' ? (
              <DepositForm balance={wallet.balance} currency={wallet.currency} />
            ) : activeTab === 'withdraw' ? (
              <WithdrawForm balance={wallet.balance} currency={wallet.currency} />
            ) : (
              <TransferForm balance={wallet.balance} currency={wallet.currency} />
            )
          ) : null}
        </div>
      </div>
    </div>
  )
}
