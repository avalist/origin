import { AccountProvider, createQueryClient } from '@origin/account'
import { ErrorBoundary } from '@origin/ui'
import { QueryClientProvider } from '@tanstack/react-query'
import { useState } from 'react'
import { createBrowserRouter, RouterProvider } from 'react-router'
import { accountApi, accountTexts } from '../shared/account'
import { CrashPage } from './CrashPage'
import { SessionGate } from './SessionGate'

/** A data router, because only that kind can hold back a navigation that would lose an unsaved form. */
const createRouter = () =>
  createBrowserRouter([{ path: '*', element: <SessionGate />, errorElement: <CrashPage /> }])

export function App() {
  const [queryClient] = useState(createQueryClient)
  const [router] = useState(createRouter)
  return (
    <ErrorBoundary fallback={<CrashPage />}>
      <QueryClientProvider client={queryClient}>
        <AccountProvider api={accountApi} texts={accountTexts}>
          <RouterProvider router={router} />
        </AccountProvider>
      </QueryClientProvider>
    </ErrorBoundary>
  )
}
