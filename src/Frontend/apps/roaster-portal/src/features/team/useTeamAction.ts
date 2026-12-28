import { useMutation, useQueryClient } from '@tanstack/react-query'
import { teamQuery } from './queries'

/** A change to one person or invitation. Its failure is kept above the list, because the row may be gone. */
export function useTeamAction(onDone: (message: string) => void) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ send }: { send: () => Promise<unknown>; message: string }) => send(),
    onSettled: () => client.invalidateQueries({ queryKey: teamQuery.queryKey }),
    onSuccess: (_, { message }) => onDone(message),
  })
}
