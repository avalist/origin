import { AccountProvider, createQueryClient } from '@origin/account'
import { ErrorBoundary } from '@origin/ui'
import { QueryClientProvider } from '@tanstack/react-query'
import { useState } from 'react'
import { BrowserRouter } from 'react-router'
import { accountApi, accountTexts } from '../shared/account'
import { CrashPage } from './CrashPage'
import { SessionGate } from './SessionGate'

export function App() {
  const [queryClient] = useState(createQueryClient)
  return (
    <ErrorBoundary fallback={<CrashPage />}>
      <QueryClientProvider client={queryClient}>
        <AccountProvider api={accountApi} texts={accountTexts}>
          <BrowserRouter>
            <SessionGate />
          </BrowserRouter>
        </AccountProvider>
      </QueryClientProvider>
    </ErrorBoundary>
  )
}
