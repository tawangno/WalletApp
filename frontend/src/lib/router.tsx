import { createBrowserRouter } from 'react-router-dom'
import { lazy, Suspense } from 'react'

const LoginPage = lazy(() => import('@/pages/auth/LoginPage'))
const RegisterPage = lazy(() => import('@/pages/auth/RegisterPage'))
const DashboardPage = lazy(() => import('@/pages/dashboard/DashboardPage'))
const WalletPage = lazy(() => import('@/pages/wallet/WalletPage'))
const TransactionsPage = lazy(() => import('@/pages/transactions/TransactionsPage'))
const AdminPage = lazy(() => import('@/pages/admin/AdminPage'))

import ProtectedRoute from '@/components/ui/ProtectedRoute'
import Layout from '@/components/ui/Layout'

const Fallback = () => (
  <div className="flex h-screen items-center justify-center">
    <div className="h-8 w-8 animate-spin rounded-full border-4 border-blue-500 border-t-transparent" />
  </div>
)

export const router = createBrowserRouter([
  { path: '/login', element: <Suspense fallback={<Fallback />}><LoginPage /></Suspense> },
  { path: '/register', element: <Suspense fallback={<Fallback />}><RegisterPage /></Suspense> },
  {
    element: <ProtectedRoute />,
    children: [
      {
        element: <Layout />,
        children: [
          { path: '/', element: <Suspense fallback={<Fallback />}><DashboardPage /></Suspense> },
          { path: '/wallet', element: <Suspense fallback={<Fallback />}><WalletPage /></Suspense> },
          { path: '/transactions', element: <Suspense fallback={<Fallback />}><TransactionsPage /></Suspense> },
        ],
      },
    ],
  },
  {
    element: <ProtectedRoute requiredRole="Admin" />,
    children: [
      {
        element: <Layout />,
        children: [
          { path: '/admin', element: <Suspense fallback={<Fallback />}><AdminPage /></Suspense> },
        ],
      },
    ],
  },
])
