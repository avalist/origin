import { ErrorAlert } from '@origin/account'
import { Button, Card, Spinner } from '@origin/ui'
import { useEffect, useRef } from 'react'
import { formatTime } from '../../shared/time'
import { Details } from './Details'
import { activityName, changeName, formatDate } from './labels'
import { useHistory, type Change } from './queries'

/** Give it the activity as its key, so that choosing another one starts again and moves focus here. */
export function History({
  activity,
  brandNames,
}: {
  activity: string
  brandNames: Map<string, string | null>
}) {
  const history = useHistory(activity)
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])
  const changes = history.data?.pages.flatMap((page) => page.items)

  return (
    <Card aria-labelledby="history-heading" className="space-y-5">
      <h2 ref={heading} id="history-heading" tabIndex={-1}>
        ประวัติ – {activityName(activity)}
      </h2>
      {history.isError && (
        <>
          <ErrorAlert error={history.error} />
          <Button
            variant="quiet"
            loading={history.isFetching}
            onClick={() => void history.refetch()}
          >
            โหลดประวัติอีกครั้ง
          </Button>
        </>
      )}
      {history.isPending && <Spinner>กำลังโหลดประวัติ</Spinner>}
      {changes?.length === 0 && <p>ยังไม่มีการเปลี่ยนแปลง</p>}
      {changes && changes.length > 0 && (
        <ol className="space-y-5">
          {changes.map((change) => (
            <li key={change.id} className="space-y-2 border-t pt-4">
              <p className="font-semibold">
                {changeName(change.change)}{' '}
                <time dateTime={change.occurredAt} className="font-normal">
                  {formatTime(change.occurredAt)}
                </time>
              </p>
              <ChangeDetails
                change={change}
                brandName={change.brandId ? brandNames.get(change.brandId) : undefined}
              />
            </li>
          ))}
        </ol>
      )}
      {history.hasNextPage && (
        <Button
          variant="quiet"
          loading={history.isFetchingNextPage}
          onClick={() => void history.fetchNextPage()}
        >
          ดูรายการก่อนหน้า
        </Button>
      )}
    </Card>
  )
}

const ChangeDetails = ({ change, brandName }: { change: Change; brandName?: string | null }) => (
  <Details
    items={[
      ['แบรนด์', brandName ? `${brandName} (${change.brandId})` : change.brandId],
      ['เหตุผล', change.reason],
      ['ช่องทางอื่นระหว่างหยุด', change.alternateChannel],
      ['เงื่อนไขที่ผ่านแล้ว', change.gates?.join(', ')],
      ['เวอร์ชันของนโยบาย', change.policyVersion],
      ['วันสุดท้ายที่มีผล', change.endsOn && formatDate(change.endsOn)],
      [
        'ผู้ก่อตั้งที่อนุมัติ',
        change.founderName &&
          change.authorizedOn &&
          `${change.founderName}, ${formatDate(change.authorizedOn)}`,
      ],
      ['ที่เก็บหลักฐาน', change.evidenceReference],
      ['สภาพแวดล้อม', change.environment],
      ['ช่วงการกู้คืน', change.recoveryPeriod],
      ['รหัสผู้ดูแลที่บันทึก', change.operatorId],
    ]}
  />
)
