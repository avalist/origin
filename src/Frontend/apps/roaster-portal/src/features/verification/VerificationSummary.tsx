import { LoadState } from '@origin/account'
import { buttonVariants, Panel, Status } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { BadgeCheck } from 'lucide-react'
import { Link } from 'react-router'
import { formatTime } from '../../shared/labels'
import { verificationState } from './labels'
import { verificationQuery } from './queries'

/** Where the brand stands, for the owner's home page. */
export function VerificationSummary() {
  const query = useQuery(verificationQuery)
  const { data } = query
  const state = data && verificationState(data)
  return (
    <Panel
      title="ยืนยันแบรนด์"
      aside={
        <Link to="/verification" className={buttonVariants({ variant: 'quiet', size: 'small' })}>
          <BadgeCheck />
          ดูการยืนยันแบรนด์
        </Link>
      }
    >
      <LoadState query={query} loading="กำลังโหลดสถานะการยืนยัน" />
      {state && (
        <div className="space-y-1.5">
          <Status tone={state.tone}>{state.name}</Status>
          <p>{state.next}</p>
          {data.approval?.status === 'valid' && (
            <p className="text-sm text-muted-foreground">
              ผลอนุมัติใช้ได้ถึง {formatTime(data.approval.validUntil)}
            </p>
          )}
        </div>
      )}
    </Panel>
  )
}
