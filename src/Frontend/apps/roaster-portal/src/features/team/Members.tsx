import { ErrorAlert } from '@origin/account'
import { Button, Card } from '@origin/ui'
import { useState } from 'react'
import { api } from '../../shared/api'
import { rightName, roleName } from '../../shared/labels'
import { Confirm } from './Confirm'
import type { Member } from './queries'
import { RightsForm } from './RightsForm'
import { useTeamAction } from './useTeamAction'

export function Members({
  members,
  onDone,
}: {
  members: Member[]
  onDone: (message: string) => void
}) {
  // One form or question at a time.
  const [open, setOpen] = useState<{ id: string; action: 'rights' | 'remove' }>()
  const close = () => setOpen(undefined)
  const done = (message: string) => {
    close()
    onDone(message)
  }
  const change = useTeamAction(done)

  return (
    <Card aria-labelledby="members-heading" className="space-y-4">
      <h2 id="members-heading">สมาชิก</h2>
      <ErrorAlert error={change.error} />
      <ul className="space-y-4">
        {members.map((member) => (
          <li key={member.id} tabIndex={-1} className="space-y-3 border-t pt-4">
            <p className="break-all">
              <span className="font-semibold">{member.email}</span> · {roleName(member.role)}
            </p>
            <p className="text-sm text-muted-foreground">
              {member.rights.length ? member.rights.map(rightName).join(' · ') : 'ไม่มีสิทธิ์'}
            </p>
            {member.role !== 'owner' &&
              (open?.id !== member.id ? (
                <div className="flex flex-wrap gap-3">
                  <Button
                    variant="quiet"
                    aria-label={`แก้สิทธิ์ – ${member.email}`}
                    onClick={() => setOpen({ id: member.id, action: 'rights' })}
                  >
                    แก้สิทธิ์
                  </Button>
                  <Button
                    variant="quiet"
                    aria-label={`นำออก – ${member.email}`}
                    onClick={() => {
                      change.reset()
                      setOpen({ id: member.id, action: 'remove' })
                    }}
                  >
                    นำออก
                  </Button>
                </div>
              ) : open.action === 'rights' ? (
                <RightsForm member={member} onSaved={done} onCancel={close} />
              ) : (
                <Confirm
                  question={`นำ ${member.email} ออกจากทีมใช่ไหม คนนี้จะเข้าถึงแบรนด์ไม่ได้ทันที`}
                  action="ยืนยันนำออก"
                  loading={change.isPending}
                  onCancel={close}
                  onConfirm={() =>
                    change.mutate({
                      send: () =>
                        api.post('/api/v1/brand/team/members/{id}/revoke', {
                          path: { id: member.id },
                        }),
                      message: `นำ ${member.email} ออกแล้ว`,
                    })
                  }
                />
              ))}
          </li>
        ))}
      </ul>
    </Card>
  )
}
