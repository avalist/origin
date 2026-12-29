import { Button } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { LogOut } from 'lucide-react'
import { useAccount } from './account'
import { ErrorAlert } from './ErrorAlert'
import { endSession } from './session'

/** Ends the session at any step, and also serves as sign-out. */
export function EndSessionButton({ children }: { children: string }) {
  const { api } = useAccount()
  const client = useQueryClient()
  const signOut = useMutation({
    mutationFn: () => api.signOut(),
    onSuccess: () => endSession(client, { expired: false }),
  })
  return (
    <div className="shrink-0 space-y-3">
      <ErrorAlert error={signOut.error} />
      <Button variant="quiet" loading={signOut.isPending} onClick={() => signOut.mutate()}>
        <LogOut />
        {children}
      </Button>
    </div>
  )
}
