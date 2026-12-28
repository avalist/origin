import { Button } from '@origin/ui'
import { Facts } from '../../shared/Section'
import { formatTime } from '../../shared/time'
import type { Action } from './change-schema'
import type { Target } from './decision'
import { formatDate } from './labels'
import type { Controls } from './queries'

const actionNames: Record<Action, string> = {
  approve: 'อนุมัติ',
  pause: 'หยุดชั่วคราว',
  reopen: 'เปิดอีกครั้ง',
  revoke: 'เพิกถอนการอนุมัติ',
}

function actionsFor({ approval, pause }: Target): Action[] {
  const canRevoke = approval && !approval.revokedAt
  return [pause ? 'reopen' : 'pause', 'approve', ...(canRevoke ? (['revoke'] as const) : [])]
}

export const TargetActions = ({
  target,
  name,
  onOpen,
}: {
  target: Target
  /** Tells the same button of two targets apart. */
  name: string
  onOpen: (action: Action) => void
}) => (
  <div className="flex flex-wrap gap-2 border-t px-4 py-3">
    {actionsFor(target).map((action) => (
      <Button
        key={action}
        variant="quiet"
        aria-label={`${actionNames[action]} – ${name}`}
        onClick={() => onOpen(action)}
      >
        {actionNames[action]}
      </Button>
    ))}
  </div>
)

/** What is saved for one activity, or for one brand in it. */
export function TargetRecord({
  target: { approval, pause },
  settings,
  empty,
}: {
  target: Target
  settings: Controls
  empty: string
}) {
  if (!approval && !pause) return <p className="px-4 pt-1 pb-4 text-muted-foreground">{empty}</p>
  // An approval does not carry over to another environment, or past a restore.
  const isElsewhere =
    approval &&
    (approval.environment !== settings.environment ||
      approval.recoveryPeriod !== settings.recoveryPeriod)
  const items: [string, string | null | undefined][] = [
    ['หยุดเมื่อ', pause && formatTime(pause.pausedAt)],
    ['เหตุผลที่หยุด', pause?.reason],
    ['ช่องทางอื่นระหว่างหยุด', pause?.alternateChannel],
    ['อนุมัติเมื่อ', approval && formatTime(approval.approvedAt)],
    ['เพิกถอนเมื่อ', approval?.revokedAt && formatTime(approval.revokedAt)],
    ['วันสุดท้ายที่มีผล', approval && (approval.endsOn ? formatDate(approval.endsOn) : 'ไม่กำหนด')],
    ['เงื่อนไขที่ผ่านแล้ว', approval?.gates.join(', ')],
    ['เวอร์ชันของนโยบาย', approval?.policyVersion],
    ['ผู้ก่อตั้งที่อนุมัติ', approval && `${approval.founderName}, ${formatDate(approval.authorizedOn)}`],
    ['ที่เก็บหลักฐาน', approval?.evidenceReference],
  ]
  return (
    <>
      {isElsewhere && (
        <p className="px-4 pt-1 pb-3">
          การอนุมัติด้านล่างเป็นของสภาพแวดล้อมอื่นหรือของช่วงก่อนการกู้คืนระบบ จึงใช้ที่นี่ไม่ได้
        </p>
      )}
      <Facts items={items.filter(([, value]) => value)} />
    </>
  )
}
