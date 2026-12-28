import { ErrorAlert } from '@origin/account'
import { Button, Confirm, Panel, Status, Table } from '@origin/ui'
import { useState } from 'react'
import { api } from '../../shared/api'
import { formatTime, rightName } from '../../shared/labels'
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
    <Panel title="คำเชิญที่รออยู่" flush>
      {change.error && (
        <div className="px-4 pb-3">
          <ErrorAlert error={change.error} />
        </div>
      )}
      {invitations.length === 0 ? (
        <p className="px-4 pb-4">ไม่มีคำเชิญที่รออยู่</p>
      ) : (
        <Table label="คำเชิญที่รออยู่" columns={['อีเมลและสิทธิ์', 'สถานะ', '']}>
          {invitations.map(({ id, email, rights, status, emailStatus, expiresAt }) => (
            <Table.Body key={id} tabIndex={-1}>
              <Table.Row>
                <Table.Head>
                  <span className="block min-w-44 wrap-anywhere">{email}</span>
                  <span className="block text-sm font-normal text-muted-foreground">
                    {rights.length ? rights.map(rightName).join(' · ') : 'ไม่มีสิทธิ์'}
                  </span>
                </Table.Head>
                <Table.Cell>
                  <Status tone={status === 'expired' ? 'stop' : 'wait'}>
                    {status === 'expired' ? 'หมดอายุแล้ว' : 'รอตอบรับ'}
                  </Status>
                  {status !== 'expired' && (
                    <span className="block text-sm text-muted-foreground">
                      ใช้ได้ถึง {formatTime(expiresAt)}
                    </span>
                  )}
                  <span
                    className={`block text-sm ${emailStatus === 'failed' ? 'font-medium text-status-stop' : 'text-muted-foreground'}`}
                  >
                    {emailStatusNames[emailStatus] ?? emailStatus}
                  </span>
                </Table.Cell>
                <Table.Cell>
                  {withdrawing !== id && (
                    <div className="flex gap-2 xl:justify-end">
                      <Button
                        variant="quiet"
                        size="small"
                        aria-label={`ส่งอีกครั้ง – ${email}`}
                        loading={change.isPending}
                        onClick={() =>
                          change.mutate({
                            send: () =>
                              api.post('/api/v1/brand/team/invitations/{id}/resend', {
                                path: { id },
                              }),
                            message: `สร้างลิงก์ใหม่ให้ ${email} แล้ว`,
                          })
                        }
                      >
                        ส่งอีกครั้ง
                      </Button>
                      <Button
                        variant="quiet"
                        size="small"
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
                </Table.Cell>
              </Table.Row>
              {withdrawing === id && (
                <Table.Extra columns={3}>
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
                </Table.Extra>
              )}
            </Table.Body>
          ))}
        </Table>
      )}
    </Panel>
  )
}
