import { ErrorAlert } from '@origin/account'
import { Button, Confirm, Panel, Table } from '@origin/ui'
import { useState } from 'react'
import { api } from '../../shared/api'
import { rightName, roleName } from '../../shared/labels'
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
    <Panel title="สมาชิก" flush>
      {change.error && (
        <div className="px-4 pb-3">
          <ErrorAlert error={change.error} />
        </div>
      )}
      <Table label="สมาชิก" columns={['อีเมลและสิทธิ์', 'บทบาท', '']}>
        {members.map((member) => (
          <Table.Body key={member.id} tabIndex={-1}>
            <Table.Row>
              <Table.Head>
                <span className="block min-w-44 wrap-anywhere">{member.email}</span>
                <span className="block text-sm font-normal text-muted-foreground">
                  {member.rights.length ? member.rights.map(rightName).join(' · ') : 'ไม่มีสิทธิ์'}
                </span>
              </Table.Head>
              <Table.Cell className="whitespace-nowrap">{roleName(member.role)}</Table.Cell>
              <Table.Cell>
                {member.role !== 'owner' && open?.id !== member.id && (
                  <div className="flex gap-2 xl:justify-end">
                    <Button
                      variant="quiet"
                      size="small"
                      aria-label={`แก้สิทธิ์ – ${member.email}`}
                      onClick={() => setOpen({ id: member.id, action: 'rights' })}
                    >
                      แก้สิทธิ์
                    </Button>
                    <Button
                      variant="quiet"
                      size="small"
                      aria-label={`นำออก – ${member.email}`}
                      onClick={() => {
                        change.reset()
                        setOpen({ id: member.id, action: 'remove' })
                      }}
                    >
                      นำออก
                    </Button>
                  </div>
                )}
              </Table.Cell>
            </Table.Row>
            {open?.id === member.id && (
              <Table.Extra columns={3}>
                {open.action === 'rights' ? (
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
                )}
              </Table.Extra>
            )}
          </Table.Body>
        ))}
      </Table>
    </Panel>
  )
}
