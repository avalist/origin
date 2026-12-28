import { ErrorAlert } from '@origin/account'
import { Button, Panel, Spinner } from '@origin/ui'
import { formatTime } from '../../shared/time'
import { Details } from './Details'
import { changeName, formatDate } from './labels'
import { useHistory, type Change } from './queries'

/** Every change to one activity and its brands, newest first. */
export function History({
  activity,
  brandNames,
}: {
  activity: string
  brandNames: Map<string, string | null>
}) {
  const history = useHistory(activity)
  const changes = history.data?.pages.flatMap((page) => page.items)

  return (
    <Panel title="ประวัติ">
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
        <ol className="space-y-3">
          {changes.map((change) => (
            <li key={change.id} className="space-y-1 border-t pt-3 first:border-t-0 first:pt-0">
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
    </Panel>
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
