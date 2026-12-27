import { ErrorBoundary } from '@origin/ui'
import { QueryClientProvider } from '@tanstack/react-query'
import { useState } from 'react'
import { BrowserRouter } from 'react-router'
import { CrashPage } from './CrashPage'
import { createQueryClient } from './query-client'
import { SessionGate } from './SessionGate'

export function App() {
  const [queryClient] = useState(createQueryClient)
  return (
    <ErrorBoundary fallback={<CrashPage />}>
      <QueryClientProvider client={queryClient}>
        <BrowserRouter>
          <SessionGate />
        </BrowserRouter>
      </QueryClientProvider>
    </ErrorBoundary>
  )
}
