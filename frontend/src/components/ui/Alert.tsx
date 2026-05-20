type AlertVariant = 'error' | 'success' | 'info'

const variantStyles: Record<AlertVariant, string> = {
  error: 'bg-red-50 text-red-600 border-red-100',
  success: 'bg-green-50 text-green-700 border-green-100',
  info: 'bg-blue-50 text-blue-700 border-blue-100',
}

export function Alert({
  variant = 'error',
  children,
}: {
  variant?: AlertVariant
  children: React.ReactNode
}) {
  return (
    <div className={`rounded-lg border px-4 py-3 text-sm ${variantStyles[variant]}`} role="alert">
      {children}
    </div>
  )
}

export function ErrorMessage({ message }: { message: string }) {
  return <Alert variant="error">{message}</Alert>
}

export function SuccessMessage({ message }: { message: string }) {
  return <Alert variant="success">{message}</Alert>
}
