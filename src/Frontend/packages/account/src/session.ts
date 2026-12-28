import { ProblemDetailsError, type components } from '@origin/api-client'
import { useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import { useAccount } from './account'

export type Session =
  | { signedOut: true; expired: boolean }
  | ({ signedOut: false } & components['schemas']['SessionResponse'])

const sessionKey = ['session'] as const

export const isAuthenticationRequired = (error: unknown) =>
  error instanceof ProblemDetailsError && error.code === 'authentication_required'

/** Removes everything read while signed in, so that the next person at this browser cannot see it. */
const dropPrivateData = (client: QueryClient) =>
  client.removeQueries({ predicate: (query) => query.queryKey[0] !== sessionKey[0] })

export async function endSession(client: QueryClient, { expired }: { expired: boolean }) {
  // A read that is still on its way must not bring the signed-in state back.
  await client.cancelQueries({ queryKey: sessionKey })
  client.setQueryData<Session>(sessionKey, { signedOut: true, expired })
  dropPrivateData(client)
}

/**
 * Records a step that the server has already confirmed. The signed-out state is left alone, and the server is asked
 * again for the rest.
 */
export async function advanceSession(client: QueryClient, stage: string) {
  await client.cancelQueries({ queryKey: sessionKey })
  client.setQueryData<Session>(sessionKey, (session) =>
    session && !session.signedOut ? { ...session, stage } : session,
  )
  await refreshSession(client)
}

/** Asks the server which step the session is at. Call it after every step. */
export const refreshSession = (client: QueryClient) =>
  client.invalidateQueries({ queryKey: sessionKey })

/** The server decides what the session may do. Asking does not keep the session alive. */
export function useSession() {
  const { api } = useAccount()
  const client = useQueryClient()
  return useQuery({
    queryKey: sessionKey,
    queryFn: async ({ signal }): Promise<Session> => {
      try {
        const session = await api.session(signal)
        return { signedOut: false, ...session }
      } catch (error) {
        if (!isAuthenticationRequired(error)) throw error
        const previous = client.getQueryData<Session>(sessionKey)
        // Once signed out there is nothing private left, and a public page may be reading something of its own.
        if (!previous?.signedOut) dropPrivateData(client)
        const expired = previous !== undefined && (!previous.signedOut || previous.expired)
        return { signedOut: true, expired }
      }
    },
    // Notices that the session has ended even when the page is left alone.
    refetchInterval: 60_000,
  })
}
