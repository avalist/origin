import { ErrorAlert } from '@origin/account'
import { Button, ConfirmDialog, Status, Table } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { RotateCw, X } from 'lucide-react'
import { useState } from 'react'
import { api } from '../../shared/api'
import { formatTime } from '../../shared/time'
import { invitationErrors } from './invitation-errors'
import { emailStatusName, invitationStatusName, invitationTone } from './labels'
import { brandsKey, type BrandDetail, type OwnerInvitation } from './queries'

export function OwnerInvitations({
  brand,
  onDone,
  focusTop,
}: {
  brand: BrandDetail
  onDone: (message: string) => void
  focusTop: () => void
}) {
  const client = useQueryClient()
  const [withdrawing, setWithdrawing] = useState<OwnerInvitation>()
  const change = useMutation({
    mutationFn: ({ send }: { id: string; send: () => Promise<unknown>; message: string }) => send(),
    onSettled: () => client.invalidateQueries({ queryKey: brandsKey }),
    onSuccess: (_, { message }) => {
      setWithdrawing(undefined)
      onDone(message)
    },
  })

  const error = <ErrorAlert error={change.error} texts={invitationErrors} />

  return (
    <>
      {/* Kept above the list, because the row may have changed. */}
      {change.error && !withdrawing && <div className="px-4 pb-3">{error}</div>}
      {brand.ownerInvitations.length === 0 ? (
        <p className="border-t px-4 py-3 text-muted-foreground">ยังไม่เคยเชิญเจ้าของ</p>
      ) : (
        <Table label="คำเชิญเจ้าของ" columns={['อีเมลที่เชิญ', 'สถานะ', '']}>
          <Table.Body>
            {brand.ownerInvitations.map((invitation) => {
              const { id, email, status, emailStatus, expiresAt } = invitation
              const isSending = change.isPending && change.variables.id === id
              return (
                <Table.Row key={id}>
                  <Table.Head>
                    <span className="block min-w-44 wrap-anywhere">{email}</span>
                  </Table.Head>
                  <Table.Cell>
                    <Status tone={invitationTone(status)}>{invitationStatusName(status)}</Status>
                    {status === 'pending' && (
                      <span className="block text-sm">ใช้ได้ถึง {formatTime(expiresAt)}</span>
                    )}
                    {emailStatus && (
                      <span
                        className={`block text-sm ${emailStatus === 'failed' ? 'font-medium text-status-stop' : 'text-muted-foreground'}`}
                      >
                        {emailStatusName(emailStatus)}
                      </span>
                    )}
                  </Table.Cell>
                  <Table.Cell>
                    {(status === 'pending' || status === 'expired') && (
                      <div className="flex gap-2 xl:justify-end">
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
                                api.post(
                                  '/api/v1/admin/brands/{id}/owner-invitations/{invitationId}/resend',
                                  { path: { id: brand.id, invitationId: id } },
                                ),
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
                    )}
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
              api.post('/api/v1/admin/brands/{id}/owner-invitations/{invitationId}/revoke', {
                path: { id: brand.id, invitationId: withdrawing.id },
              }),
            message: `ยกเลิกคำเชิญของ ${withdrawing.email} แล้ว`,
          })
        }
        onClosed={focusTop}
      >
        {error}
        <p>ลิงก์ในอีเมลสำหรับ {brand.name} จะใช้ไม่ได้</p>
      </ConfirmDialog>
    </>
  )
}
