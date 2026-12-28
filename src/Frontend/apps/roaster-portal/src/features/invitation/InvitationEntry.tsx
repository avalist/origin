import { ErrorAlert, Page, refreshSession, SetupCodeForm, SignInForm } from '@origin/account'
import { Button } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Link } from 'react-router'
import { api } from '../../shared/api'
import { InvitationProblem } from './InvitationProblem'
import { InvitationSummary } from './InvitationSummary'
import { useInvitation } from './useInvitation'

/** The invitation before signing in. What the server says about the address decides the next step. */
export function InvitationEntry({ token }: { token: string | undefined }) {
  const client = useQueryClient()
  const invitation = useInvitation(token)
  const start = useMutation({
    mutationFn: () =>
      api.post('/api/v1/brand/invitations/start-setup', { body: { token: token! } }),
    onSuccess: () => refreshSession(client),
  })

  if (!token) {
    return <SignInForm expired={false} intro={<p>หากคุณได้รับคำเชิญ ให้เปิดลิงก์จากอีเมลอีกครั้ง</p>} />
  }

  const opened = invitation.data
  if (opened?.nextStep === 'sign_in') {
    return (
      <SignInForm
        expired={false}
        intro={
          <>
            <InvitationSummary invitation={opened} />
            <p>เข้าสู่ระบบด้วยบัญชีของอีเมลนี้ แล้วตอบรับคำเชิญ</p>
          </>
        }
      />
    )
  }
  if (opened?.nextStep === 'setup_code') {
    return <SetupCodeForm intro={<InvitationSummary invitation={opened} />} />
  }

  return (
    <Page title="คำเชิญ">
      {opened ? (
        <>
          <InvitationSummary invitation={opened} />
          <p>ตั้งรหัสผ่านและแอปยืนยันตัวตนก่อน แล้วจึงตอบรับคำเชิญ</p>
          <ErrorAlert error={start.error} />
          <Button loading={start.isPending} onClick={() => start.mutate()}>
            ตั้งค่าบัญชี
          </Button>
        </>
      ) : (
        <InvitationProblem invitation={invitation} />
      )}
      <p>
        <Link to="/" className="underline">
          ไปหน้าเข้าสู่ระบบ
        </Link>
      </p>
    </Page>
  )
}
