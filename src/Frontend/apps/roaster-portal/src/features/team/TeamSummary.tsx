import { ErrorAlert } from '@origin/account'
import { Button, buttonVariants, Panel, Spinner, Status } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { UsersRound } from 'lucide-react'
import { Link } from 'react-router'
import { teamQuery } from './queries'

/** The team at a glance for its owner, with the invitations that will not arrive on their own. */
export function TeamSummary() {
  const team = useQuery(teamQuery)
  const invitations = team.data?.invitations ?? []
  const expired = invitations.filter(({ status }) => status === 'expired').length
  const unsent = invitations.filter(
    ({ status, emailStatus }) => status !== 'expired' && emailStatus === 'failed',
  ).length

  return (
    <Panel
      title="ทีมงาน"
      aside={
        <Link to="/team" className={buttonVariants({ variant: 'quiet', size: 'small' })}>
          <UsersRound />
          จัดการทีมงาน
        </Link>
      }
    >
      {team.isError && (
        <>
          <ErrorAlert error={team.error} />
          <Button variant="quiet" loading={team.isFetching} onClick={() => void team.refetch()}>
            โหลดข้อมูลทีมงานอีกครั้ง
          </Button>
        </>
      )}
      {team.isPending && <Spinner>กำลังโหลดทีมงาน</Spinner>}
      {team.data && (
        <dl className="grid grid-cols-[auto_minmax(0,1fr)] gap-x-6 gap-y-2">
          <dt className="text-muted-foreground">สมาชิก</dt>
          <dd>{team.data.members.length} คน</dd>
          <dt className="text-muted-foreground">คำเชิญที่รออยู่</dt>
          <dd className="space-y-1.5">
            <p>{invitations.length ? `${invitations.length} คำเชิญ` : 'ไม่มี'}</p>
            {(unsent > 0 || expired > 0) && (
              <p className="flex flex-wrap gap-1.5">
                {unsent > 0 && <Status tone="stop">ส่งอีเมลไม่สำเร็จ {unsent}</Status>}
                {expired > 0 && <Status tone="stop">หมดอายุแล้ว {expired}</Status>}
              </p>
            )}
          </dd>
        </dl>
      )}
    </Panel>
  )
}
