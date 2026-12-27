import { ErrorBoundary } from '@origin/ui'
import { QueryClientProvider } from '@tanstack/react-query'
import { useState } from 'react'
import { BrowserRouter, Route, Routes } from 'react-router'
import { AppLayout } from './AppLayout'
import { CrashPage } from './CrashPage'
import { HomePage } from './HomePage'
import { NotFoundPage } from './NotFoundPage'
import { createQueryClient } from './query-client'

export function App() {
  const [queryClient] = useState(createQueryClient)
  return (
    <ErrorBoundary fallback={<CrashPage />}>
      <QueryClientProvider client={queryClient}>
        <BrowserRouter>
          <Routes>
            <Route element={<AppLayout />}>
              <Route index element={<HomePage />} />
              <Route path="*" element={<NotFoundPage />} />
            </Route>
          </Routes>
        </BrowserRouter>
      </QueryClientProvider>
    </ErrorBoundary>
  )
}
