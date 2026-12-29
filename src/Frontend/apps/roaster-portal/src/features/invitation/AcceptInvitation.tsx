import { EndSessionButton, ErrorAlert, Page } from '@origin/account'
import { Button } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useNavigate } from 'react-router'
import { accessKey } from '../../shared/access'
import { api } from '../../shared/api'
import { InvitationProblem } from './InvitationProblem'
import { InvitationSummary } from './InvitationSummary'
import { useInvitation } from './useInvitation'

/** The invitation after signing in. The server decides whether this account may accept it. */
export function AcceptInvitation({
  token,
  email,
  forget,
}: {
  token: string | undefined
  /** The address of the signed-in account. */
  email: string
  forget: () => void
}) {
  const client = useQueryClient()
  const navigate = useNavigate()
  const invitation = useInvitation(token)
  const leave = () => {
    forget()
    void navigate('/')
  }
  const accept = useMutation({
    mutationFn: () => api.post('/api/v1/brand/invitations/accept', { body: { token: token! } }),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: accessKey })
      leave()
    },
  })

  const opened = invitation.data
  const otherAddress = opened && opened.email.toLowerCase() !== email.toLowerCase()

  return (
    <Page title="คำเชิญ">
      {!token ? (
        <p>เปิดลิงก์จากอีเมลคำเชิญอีกครั้ง</p>
      ) : !opened ? (
        <InvitationProblem invitation={invitation} />
      ) : (
        <>
          <InvitationSummary invitation={opened} />
          {otherAddress ? (
            <>
              <p className="break-all">
                คุณเข้าสู่ระบบด้วย {email} แต่คำเชิญนี้ส่งถึง {opened.email}
              </p>
              <EndSessionButton>ออกจากระบบ</EndSessionButton>
            </>
          ) : (
            <ErrorAlert error={accept.error} />
          )}
        </>
      )}
      <div className="flex flex-wrap gap-2">
        {opened && !otherAddress && (
          <Button loading={accept.isPending} onClick={() => accept.mutate()}>
            ตอบรับคำเชิญ
          </Button>
        )}
        <Button variant="quiet" onClick={leave}>
          ไปหน้าแรก
        </Button>
      </div>
    </Page>
  )
}
