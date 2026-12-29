import { ErrorAlert } from '@origin/account'
import { Button, ConfirmDialog, Panel, Status, Table } from '@origin/ui'
import { RotateCw, X } from 'lucide-react'
import { useState } from 'react'
import { api } from '../../shared/api'
import { formatTime } from '../../shared/labels'
import type { Invitation } from './queries'
import { RightsTags } from './RightsTags'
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
  focusTop,
}: {
  invitations: Invitation[]
  onDone: (message: string) => void
  focusTop: () => void
}) {
  const [withdrawing, setWithdrawing] = useState<Invitation>()
  const change = useTeamAction((message) => {
    setWithdrawing(undefined)
    onDone(message)
  })

  return (
    <Panel title="คำเชิญที่รออยู่" flush>
      {/* Kept above the list, because the row may have changed. */}
      {change.error && !withdrawing && (
        <div className="px-4 pb-3">
          <ErrorAlert error={change.error} />
        </div>
      )}
      {invitations.length === 0 ? (
        <p className="px-4 pb-4">ไม่มีคำเชิญที่รออยู่</p>
      ) : (
        <Table label="คำเชิญที่รออยู่" columns={['อีเมลที่เชิญและสิทธิ์', 'สถานะ', '']}>
          <Table.Body>
            {invitations.map((invitation) => {
              const { id, email, rights, status, emailStatus, expiresAt } = invitation
              const isSending = change.isPending && change.variables.id === id
              return (
                <Table.Row key={id}>
                  <Table.Head>
                    <span className="block min-w-44 wrap-anywhere">{email}</span>
                    <div className="mt-1 font-normal">
                      <RightsTags rights={rights} />
                    </div>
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
                    <div className="flex gap-2 md:justify-end">
                      <Button
                        variant="quiet"
                        size="small"
                        aria-label={`ส่งอีกครั้ง – ${email}`}
                        loading={isSending}
                        disabled={change.isPending && !isSending}
                        onClick={() =>
                          change.mutate({
                            id,
                            send: () =>
                              api.post('/api/v1/brand/team/invitations/{id}/resend', {
                                path: { id },
                              }),
                            message: `สร้างลิงก์ใหม่ให้ ${email} แล้ว`,
                          })
                        }
                      >
                        <RotateCw />
                        ส่งอีกครั้ง
                      </Button>
                      <Button
                        variant="quiet"
                        size="small"
                        aria-label={`ยกเลิกคำเชิญ – ${email}`}
                        onClick={() => {
                          change.reset()
                          setWithdrawing(invitation)
                        }}
                      >
                        <X />
                        ยกเลิกคำเชิญ
                      </Button>
                    </div>
                  </Table.Cell>
                </Table.Row>
              )
            })}
          </Table.Body>
        </Table>
      )}
      <ConfirmDialog
        open={!!withdrawing}
        title={`ยกเลิกคำเชิญของ ${withdrawing?.email} ใช่ไหม`}
        action="ยืนยันยกเลิกคำเชิญ"
        cancel="เก็บคำเชิญไว้"
        loading={change.isPending}
        onCancel={() => {
          change.reset()
          setWithdrawing(undefined)
        }}
        onConfirm={() =>
          withdrawing &&
          change.mutate({
            id: withdrawing.id,
            send: () =>
              api.post('/api/v1/brand/team/invitations/{id}/revoke', {
                path: { id: withdrawing.id },
              }),
            message: `ยกเลิกคำเชิญของ ${withdrawing.email} แล้ว`,
          })
        }
        onClosed={focusTop}
      >
        <ErrorAlert error={change.error} />
        <p>ลิงก์ในอีเมลจะใช้ไม่ได้</p>
      </ConfirmDialog>
    </Panel>
  )
}
