import { ErrorAlert } from '@origin/account'
import { Button, PageHeader, Spinner } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { UserPlus } from 'lucide-react'
import { useRef, useState } from 'react'
import { InviteForm } from './InviteForm'
import { Invitations } from './Invitations'
import { Members } from './Members'
import { teamQuery } from './queries'

export function TeamPage() {
  const team = useQuery(teamQuery)
  const heading = useRef<HTMLHeadingElement>(null)
  const [notice, setNotice] = useState('')
  const [inviting, setInviting] = useState(false)

  // What was asked about may be gone from the screen afterwards, so focus goes to the top of the page.
  const focusTop = () => heading.current?.focus()
  const done = (message: string) => {
    setNotice(message)
    focusTop()
  }

  return (
    <div className="space-y-4">
      <title>ทีมงาน | Coffee Collective</title>
      <PageHeader
        title="ทีมงาน"
        headingRef={heading}
        notice={notice}
        actions={
          team.data &&
          !inviting && (
            <Button
              onClick={() => {
                setNotice('')
                setInviting(true)
              }}
            >
              <UserPlus />
              เชิญทีมงาน
            </Button>
          )
        }
      />
      {team.isError && (
        <div className="space-y-3">
          <ErrorAlert
            error={team.error}
            hint={team.data && 'ข้อมูลด้านล่างเป็นข้อมูลก่อนหน้า และอาจไม่ตรงกับตอนนี้'}
          />
          <Button variant="quiet" loading={team.isFetching} onClick={() => void team.refetch()}>
            ลองอีกครั้ง
          </Button>
        </div>
      )}
      {team.data ? (
        <div
          className={
            inviting ? 'grid items-start gap-4 xl:grid-cols-[minmax(0,1fr)_24rem]' : undefined
          }
        >
          {inviting && (
            <InviteForm
              onInvited={setNotice}
              onClose={() => {
                setInviting(false)
                focusTop()
              }}
            />
          )}
          <div className="min-w-0 space-y-4 xl:order-first">
            <Members members={team.data.members} onDone={done} focusTop={focusTop} />
            <Invitations invitations={team.data.invitations} onDone={done} focusTop={focusTop} />
          </div>
        </div>
      ) : (
        !team.isError && <Spinner>กำลังโหลดทีมงาน</Spinner>
      )}
    </div>
  )
}
