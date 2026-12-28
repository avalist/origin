import { ErrorAlert } from '@origin/account'
import { Button, PageHeader, Spinner } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { useRef, useState } from 'react'
import { InviteForm } from './InviteForm'
import { Invitations } from './Invitations'
import { Members } from './Members'
import { teamQuery } from './queries'

export function TeamPage() {
  const team = useQuery(teamQuery)
  const heading = useRef<HTMLHeadingElement>(null)
  const [notice, setNotice] = useState('')

  // What was asked about may be gone from the screen afterwards, so focus goes to the top of the page.
  const done = (message: string) => {
    setNotice(message)
    heading.current?.focus()
  }

  return (
    <div className="space-y-4">
      <title>ทีมงาน | Coffee Collective</title>
      <PageHeader title="ทีมงาน" headingRef={heading} notice={notice} />
      {team.isError && (
        <div className="space-y-4">
          <ErrorAlert error={team.error} />
          <Button loading={team.isFetching} onClick={() => void team.refetch()}>
            ลองอีกครั้ง
          </Button>
        </div>
      )}
      {team.data ? (
        <div className="grid items-start gap-4 xl:grid-cols-[minmax(0,1fr)_24rem]">
          <div className="min-w-0 space-y-4">
            <Members members={team.data.members} onDone={done} />
            <Invitations invitations={team.data.invitations} onDone={done} />
          </div>
          <InviteForm onInvited={setNotice} />
        </div>
      ) : (
        !team.isError && <Spinner>กำลังโหลดทีมงาน</Spinner>
      )}
    </div>
  )
}
