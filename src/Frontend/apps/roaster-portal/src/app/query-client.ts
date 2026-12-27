import { isTransientError } from '@origin/api-client'
import { QueryClient } from '@tanstack/react-query'

/** Reads retry twice after a transient failure. Mutations never retry, because they could be applied twice. */
export const createQueryClient = () =>
  new QueryClient({
    defaultOptions: {
      queries: {
        retry: (failures, error) => failures < 2 && isTransientError(error),
        // Otherwise a query waits silently while the browser reports that it is offline.
        networkMode: 'always',
      },
      mutations: { retry: false, networkMode: 'always' },
    },
  })
