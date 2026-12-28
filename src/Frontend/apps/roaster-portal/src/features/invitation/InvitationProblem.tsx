import { ErrorAlert } from '@origin/account'
import { isTransientError } from '@origin/api-client'
import { Button, Spinner } from '@origin/ui'
import type { useInvitation } from './useInvitation'

/** The invitation while it is being read, or why it cannot be read. */
export function InvitationProblem({
  invitation,
}: {
  invitation: ReturnType<typeof useInvitation>
}) {
  if (!invitation.isError) return <Spinner>กำลังตรวจสอบคำเชิญ</Spinner>
  return (
    <>
      <ErrorAlert error={invitation.error} />
      {isTransientError(invitation.error) && (
        <Button loading={invitation.isFetching} onClick={() => void invitation.refetch()}>
          ลองอีกครั้ง
        </Button>
      )}
    </>
  )
}
