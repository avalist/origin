import { ErrorAlert } from '@origin/account'
import { Button, Card, Confirm } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { api } from '../../shared/api'
import { formatTime } from '../../shared/time'
import { invitationErrors } from './invitation-errors'
import { emailStatusName, invitationStatusName } from './labels'
import { brandsKey, type BrandDetail } from './queries'

export function OwnerInvitations({
  brand,
  onDone,
}: {
  brand: BrandDetail
  onDone: (message: string) => void
}) {
  const client = useQueryClient()
  const [withdrawing, setWithdrawing] = useState<string>()
  // Its failure is kept above the list, because the row may have changed.
  const change = useMutation({
    mutationFn: ({ send }: { send: () => Promise<unknown>; message: string }) => send(),
    onSettled: () => client.invalidateQueries({ queryKey: brandsKey }),
    onSuccess: (_, { message }) => {
      setWithdrawing(undefined)
      onDone(message)
    },
  })

  return (
    <Card aria-labelledby="invitations-heading" className="space-y-4">
      <h2 id="invitations-heading">คำเชิญเจ้าของ</h2>
      <ErrorAlert error={change.error} texts={invitationErrors} />
      {brand.ownerInvitations.length === 0 && <p>ยังไม่เคยเชิญเจ้าของ</p>}
      <ul className="space-y-4">
        {brand.ownerInvitations.map(({ id, email, status, emailStatus, expiresAt }) => {
          const path = { id: brand.id, invitationId: id }
          return (
            <li key={id} tabIndex={-1} className="space-y-3 border-t pt-4">
              <p className="font-semibold break-all">{email}</p>
              <p>
                {invitationStatusName(status)}
                {status === 'pending' && ` ถึง ${formatTime(expiresAt)}`}
                {emailStatus && ` · ${emailStatusName(emailStatus)}`}
              </p>
              {(status === 'pending' || status === 'expired') &&
                (withdrawing === id ? (
                  <Confirm
                    question={`ยกเลิกคำเชิญของ ${email} สำหรับ ${brand.name} ใช่ไหม ลิงก์ในอีเมลจะใช้ไม่ได้`}
                    action="ยืนยันยกเลิกคำเชิญ"
                    loading={change.isPending}
                    onCancel={() => setWithdrawing(undefined)}
                    onConfirm={() =>
                      change.mutate({
                        send: () =>
                          api.post(
                            '/api/v1/admin/brands/{id}/owner-invitations/{invitationId}/revoke',
                            { path },
                          ),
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
                            api.post(
                              '/api/v1/admin/brands/{id}/owner-invitations/{invitationId}/resend',
                              { path },
                            ),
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
                ))}
            </li>
          )
        })}
      </ul>
    </Card>
  )
}
