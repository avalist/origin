import { useMutation, useQueryClient } from '@tanstack/react-query'
import { teamQuery } from './queries'

/** A change to one person or invitation, named by its id. Its failure is kept apart from the row, which may be gone. */
export function useTeamAction(onDone: (message: string) => void) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ send }: { id: string; send: () => Promise<unknown>; message: string }) => send(),
    onSettled: () => client.invalidateQueries({ queryKey: teamQuery.queryKey }),
    onSuccess: (_, { message }) => onDone(message),
  })
}
