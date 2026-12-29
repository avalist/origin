import { ErrorAlert } from '@origin/account'
import { Button, ConfirmDialog, Panel, Table } from '@origin/ui'
import { Pencil, UserMinus } from 'lucide-react'
import { useState, type ReactNode } from 'react'
import { api } from '../../shared/api'
import { roleName } from '../../shared/labels'
import type { Member } from './queries'
import { RightsForm } from './RightsForm'
import { RightsTags } from './RightsTags'
import { useTeamAction } from './useTeamAction'

export function Members({
  members,
  onDone,
  focusTop,
}: {
  members: Member[]
  onDone: (message: string) => void
  focusTop: () => void
}) {
  // One form at a time.
  const [editing, setEditing] = useState<string>()
  const [removing, setRemoving] = useState<Member>()
  const change = useTeamAction((message) => {
    setRemoving(undefined)
    onDone(message)
  })

  return (
    <Panel title="สมาชิก" flush aside={<Count>{members.length} คน</Count>}>
      <Table label="สมาชิก" columns={['อีเมลและบทบาท', 'สิทธิ์', '']}>
        {members.map((member) => (
          <Table.Body key={member.id} tabIndex={-1}>
            <Table.Row>
              <Table.Head>
                <span className="block min-w-44 wrap-anywhere">{member.email}</span>
                <span className="block text-sm font-normal text-muted-foreground">
                  {roleName(member.role)}
                </span>
              </Table.Head>
              <Table.Cell wide>
                {member.role === 'owner' ? 'ทุกสิทธิ์' : <RightsTags rights={member.rights} />}
              </Table.Cell>
              <Table.Cell>
                {member.role !== 'owner' && editing !== member.id && (
                  <div className="flex gap-2 md:justify-end">
                    <Button
                      variant="quiet"
                      size="small"
                      aria-label={`แก้สิทธิ์ – ${member.email}`}
                      onClick={() => setEditing(member.id)}
                    >
                      <Pencil />
                      แก้สิทธิ์
                    </Button>
                    <Button
                      variant="quiet"
                      size="small"
                      aria-label={`นำออก – ${member.email}`}
                      onClick={() => {
                        change.reset()
                        setRemoving(member)
                      }}
                    >
                      <UserMinus />
                      นำออก
                    </Button>
                  </div>
                )}
              </Table.Cell>
            </Table.Row>
            {editing === member.id && (
              <Table.Extra columns={3}>
                <RightsForm
                  member={member}
                  onSaved={(message) => {
                    setEditing(undefined)
                    onDone(message)
                  }}
                  onCancel={() => setEditing(undefined)}
                />
              </Table.Extra>
            )}
          </Table.Body>
        ))}
      </Table>
      <ConfirmDialog
        open={!!removing}
        title={`นำ ${removing?.email} ออกจากทีมใช่ไหม`}
        action="ยืนยันนำออก"
        loading={change.isPending}
        onCancel={() => {
          change.reset()
          setRemoving(undefined)
        }}
        onConfirm={() =>
          removing &&
          change.mutate({
            id: removing.id,
            send: () =>
              api.post('/api/v1/brand/team/members/{id}/revoke', { path: { id: removing.id } }),
            message: `นำ ${removing.email} ออกแล้ว`,
          })
        }
        onClosed={focusTop}
      >
        <ErrorAlert error={change.error} />
        <p>คนนี้จะเข้าถึงแบรนด์ไม่ได้ทันที</p>
      </ConfirmDialog>
    </Panel>
  )
}

const Count = ({ children }: { children: ReactNode }) => (
  <span className="text-sm text-muted-foreground">{children}</span>
)
