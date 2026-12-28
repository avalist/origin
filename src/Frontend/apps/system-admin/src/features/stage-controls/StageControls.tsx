import { PageHeader, Table } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { useEffect, useRef } from 'react'
import { Link, Navigate, useSearchParams } from 'react-router'
import { LoadState } from '../../shared/LoadState'
import { activityName, formatDate } from './labels'
import { controlsQuery, type ActivityControl } from './queries'
import { RecoveryHold } from './RecoveryHold'
import { TargetStatus } from './TargetStatus'

/** Every activity. Each one is changed on its own page. */
export function StageControls() {
  const [params] = useSearchParams()
  const activity = params.get('activity')
  const brand = params.get('brand')
  // Links from before each activity had its own page.
  if (activity)
    return (
      <Navigate
        replace
        to={`/stage-controls/${encodeURIComponent(activity)}${brand ? `?${new URLSearchParams({ brand })}` : ''}`}
      />
    )
  return <Activities />
}

function Activities() {
  const controls = useQuery(controlsQuery)
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])
  const { data } = controls

  return (
    <div className="space-y-4">
      <title>ควบคุมกิจกรรม | Coffee Collective</title>
      <PageHeader
        title="ควบคุมกิจกรรม"
        headingRef={heading}
        description="กิจกรรมจริงจะทำงานได้เมื่อมีการอนุมัติที่ยังมีผลเท่านั้น"
      />
      <LoadState query={controls} loading="กำลังโหลดสถานะกิจกรรม" />
      {data && (
        <>
          <RecoveryHold hold={data.recoveryHold} />
          <div className="overflow-clip rounded-plate border">
            <Table
              label="กิจกรรมทั้งหมด"
              columns={['กิจกรรม', 'สถานะ', 'วันสุดท้ายที่มีผล', 'แบรนด์ที่กำหนดแยก']}
            >
              <Table.Body>
                {data.activities.map((control) => (
                  <Table.Row key={control.activity} className="hover:bg-card">
                    <Table.Head>
                      <Link
                        to={`/stage-controls/${control.activity}`}
                        className="break-words underline decoration-input underline-offset-4 after:absolute after:inset-0"
                      >
                        {activityName(control.activity)}
                      </Link>
                    </Table.Head>
                    <Table.Cell>
                      <TargetStatus status={control.status} />
                    </Table.Cell>
                    <Table.Cell className="text-muted-foreground">
                      {control.approval &&
                        !control.approval.revokedAt &&
                        (control.approval.endsOn ? formatDate(control.approval.endsOn) : 'ไม่กำหนด')}
                    </Table.Cell>
                    <Table.Cell className="text-muted-foreground">{brandsText(control)}</Table.Cell>
                  </Table.Row>
                ))}
              </Table.Body>
            </Table>
          </div>
        </>
      )}
    </div>
  )
}

function brandsText({ brands }: ActivityControl) {
  if (brands.length === 0) return ''
  const paused = brands.filter(({ pause }) => pause).length
  return `${brands.length} แบรนด์${paused ? ` · หยุดอยู่ ${paused}` : ''}`
}
