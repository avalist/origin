import { isTransientError } from '@origin/api-client'
import { MutationCache, QueryCache, QueryClient } from '@tanstack/react-query'
import { endSession, isAuthenticationRequired } from '../shared/session'

/** Reads retry twice after a transient failure. Mutations never retry, because they could be applied twice. */
export const createQueryClient = () => {
  // Any request can be the first to learn that the session has ended.
  const onError = (error: Error) => {
    if (isAuthenticationRequired(error)) void endSession(client, { expired: true })
  }
  const client: QueryClient = new QueryClient({
    queryCache: new QueryCache({ onError }),
    mutationCache: new MutationCache({ onError }),
    defaultOptions: {
      queries: {
        retry: (failures, error) => failures < 2 && isTransientError(error),
        // Otherwise a query waits silently while the browser reports that it is offline.
        networkMode: 'always',
      },
      // Passwords and codes are not kept after the form that sent them is gone.
      mutations: { retry: false, networkMode: 'always', gcTime: 0 },
    },
  })
  return client
}
