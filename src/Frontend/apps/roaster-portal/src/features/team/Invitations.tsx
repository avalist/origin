import { ErrorAlert } from '@origin/account'
import { Button, Card } from '@origin/ui'
import { useState } from 'react'
import { api } from '../../shared/api'
import { formatTime, rightName } from '../../shared/labels'
import { Confirm } from './Confirm'
import type { Invitation } from './queries'
import { useTeamAction } from './useTeamAction'

// None of these says that the email reached anyone.
const emailStatusNames: Record<string, string> = {
  waiting: 'รอส่งอีเมล',
  accepted_by_server: 'เซิร์ฟเวอร์อีเมลรับไว้แล้ว',
  retrying: 'กำลังลองส่งอีเมลอีกครั้ง',
  failed: 'ส่งอีเมลไม่สำเร็จ',
  off: 'ระบบอีเมลปิดอยู่ จึงไม่ได้ส่ง',
}

export function Invitations({
  invitations,
  onDone,
}: {
  invitations: Invitation[]
  onDone: (message: string) => void
}) {
  const [withdrawing, setWithdrawing] = useState<string>()
  const change = useTeamAction((message) => {
    setWithdrawing(undefined)
    onDone(message)
  })

  return (
    <Card aria-labelledby="invitations-heading" className="space-y-4">
      <h2 id="invitations-heading">คำเชิญที่รออยู่</h2>
      <ErrorAlert error={change.error} />
      {invitations.length === 0 && <p>ไม่มีคำเชิญที่รออยู่</p>}
      <ul className="space-y-4">
        {invitations.map(({ id, email, rights, status, emailStatus, expiresAt }) => (
          <li key={id} tabIndex={-1} className="space-y-3 border-t pt-4">
            <p className="font-semibold break-all">{email}</p>
            <p>
              {status === 'expired' ? 'หมดอายุแล้ว' : `รอตอบรับ ถึง ${formatTime(expiresAt)}`} ·{' '}
              {emailStatusNames[emailStatus] ?? emailStatus}
            </p>
            <p className="text-sm text-muted-foreground">
              {rights.length ? rights.map(rightName).join(' · ') : 'ไม่มีสิทธิ์'}
            </p>
            {withdrawing === id ? (
              <Confirm
                question={`ยกเลิกคำเชิญของ ${email} ใช่ไหม ลิงก์ในอีเมลจะใช้ไม่ได้`}
                action="ยืนยันยกเลิกคำเชิญ"
                loading={change.isPending}
                onCancel={() => setWithdrawing(undefined)}
                onConfirm={() =>
                  change.mutate({
                    send: () =>
                      api.post('/api/v1/brand/team/invitations/{id}/revoke', { path: { id } }),
                    message: `ยกเลิกคำเชิญของ ${email} แล้ว`,
                  })
                }
              />
            ) : (
              <div className="flex flex-wrap gap-3">
                <Button
                  variant="quiet"
                  aria-label={`ส่งอีกครั้ง – ${email}`}
                  loading={change.isPending}
                  onClick={() =>
                    change.mutate({
                      send: () =>
                        api.post('/api/v1/brand/team/invitations/{id}/resend', { path: { id } }),
                      message: `สร้างลิงก์ใหม่ให้ ${email} แล้ว`,
                    })
                  }
                >
                  ส่งอีกครั้ง
                </Button>
                <Button
                  variant="quiet"
                  aria-label={`ยกเลิกคำเชิญ – ${email}`}
                  onClick={() => {
                    change.reset()
                    setWithdrawing(id)
                  }}
                >
                  ยกเลิกคำเชิญ
                </Button>
              </div>
            )}
          </li>
        ))}
      </ul>
    </Card>
  )
}
