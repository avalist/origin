import { Button, Card } from '@origin/ui'
import { useId, useRef, useState } from 'react'
import { formatTime } from '../../shared/time'
import type { Action } from './change-schema'
import { ChangeForm } from './ChangeForm'
import { Details } from './Details'
import { activityName, formatDate, statusName } from './labels'
import type { ActivityControl, BrandControl, Controls } from './queries'

const actionNames: Record<Action, string> = {
  approve: 'อนุมัติ',
  pause: 'หยุดชั่วคราว',
  reopen: 'เปิดอีกครั้ง',
  revoke: 'เพิกถอนการอนุมัติ',
}

function actionsFor({ approval, pause }: ActivityControl | BrandControl): Action[] {
  const canRevoke = approval && !approval.revokedAt
  return [pause ? 'reopen' : 'pause', 'approve', ...(canRevoke ? (['revoke'] as const) : [])]
}

export function ActivityCard({
  control,
  controls,
  onSaved,
  onShowHistory,
}: {
  control: ActivityControl
  controls: Controls
  onSaved: (message: string) => void
  onShowHistory: () => void
}) {
  const headingId = useId()
  const heading = useRef<HTMLHeadingElement>(null)
  const [open, setOpen] = useState<{ action: Action; brandId: string | null }>()
  const name = activityName(control.activity)

  // The button that opened the form may be gone afterwards, so focus goes to the activity.
  const close = () => {
    setOpen(undefined)
    heading.current?.focus()
  }
  const actions = (
    target: ActivityControl | BrandControl,
    brandId: string | null,
    brandName?: string | null,
  ) =>
    // One form at a time, so that its text is not lost by opening another.
    !open && (
      <div className="flex flex-wrap gap-3">
        {actionsFor(target).map((action) => (
          <Button
            key={action}
            variant="quiet"
            aria-label={`${actionNames[action]} – ${name}${brandId ? ` แบรนด์ ${brandName ?? brandId}` : ''}`}
            onClick={() => setOpen({ action, brandId })}
          >
            {actionNames[action]}
          </Button>
        ))}
        {brandId === null && (
          <Button variant="quiet" aria-label={`ประวัติ – ${name}`} onClick={onShowHistory}>
            ประวัติ
          </Button>
        )}
      </div>
    )

  return (
    <Card aria-labelledby={headingId} className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 ref={heading} id={headingId} tabIndex={-1}>
          {name}
        </h2>
        <StatusBadge status={control.status} />
      </div>
      <TargetDetails target={control} controls={controls} />
      {actions(control, null)}

      {control.brands.length > 0 && (
        <section aria-label={`รายแบรนด์ – ${name}`} className="space-y-4">
          <h3 className="font-semibold">รายแบรนด์</h3>
          <ul className="space-y-4">
            {control.brands.map((brand) => (
              <li key={brand.brandId} className="space-y-3 border-t pt-4">
                <div className="flex flex-wrap items-center justify-between gap-3">
                  <span className="break-all">
                    {brand.brandName && (
                      <span className="block font-medium">{brand.brandName}</span>
                    )}
                    {brand.brandId}
                  </span>
                  <StatusBadge status={brand.status} />
                </div>
                <TargetDetails target={brand} controls={controls} />
                {actions(brand, brand.brandId, brand.brandName)}
              </li>
            ))}
          </ul>
        </section>
      )}

      {open && (
        <ChangeForm
          action={open.action}
          control={control}
          brandId={open.brandId}
          onCancel={close}
          onSaved={(message) => {
            close()
            onSaved(message)
          }}
        />
      )}
    </Card>
  )
}

/** The words carry the meaning. The four taste colours are kept for coffee. */
function StatusBadge({ status }: { status: string }) {
  const look =
    status === 'approved'
      ? 'bg-primary text-primary-foreground'
      : status === 'paused'
        ? 'bg-foreground text-background'
        : 'border border-input'
  return (
    <span className={`rounded-pill px-4 py-1 font-medium ${look}`}>
      <span className="sr-only">สถานะ: </span>
      {statusName(status)}
    </span>
  )
}

function TargetDetails({
  target: { approval, pause },
  controls,
}: {
  target: ActivityControl | BrandControl
  controls: Controls
}) {
  if (!approval && !pause) return null
  // An approval does not carry over to another environment, or past a restore.
  const isElsewhere =
    approval &&
    (approval.environment !== controls.environment ||
      approval.recoveryPeriod !== controls.recoveryPeriod)
  return (
    <div className="space-y-4">
      {isElsewhere && <p>การอนุมัติด้านล่างเป็นของสภาพแวดล้อมอื่นหรือของช่วงก่อนการกู้คืนระบบ จึงใช้ที่นี่ไม่ได้</p>}
      <Details
        items={[
          ['หยุดเมื่อ', pause && formatTime(pause.pausedAt)],
          ['เหตุผลที่หยุด', pause?.reason],
          ['ช่องทางอื่นระหว่างหยุด', pause?.alternateChannel],
          ['อนุมัติเมื่อ', approval && formatTime(approval.approvedAt)],
          ['เพิกถอนเมื่อ', approval?.revokedAt && formatTime(approval.revokedAt)],
          ['วันสุดท้ายที่มีผล', approval && (approval.endsOn ? formatDate(approval.endsOn) : 'ไม่กำหนด')],
          ['เงื่อนไขที่ผ่านแล้ว', approval?.gates.join(', ')],
          ['เวอร์ชันของนโยบาย', approval?.policyVersion],
          [
            'ผู้ก่อตั้งที่อนุมัติ',
            approval && `${approval.founderName}, ${formatDate(approval.authorizedOn)}`,
          ],
          ['ที่เก็บหลักฐาน', approval?.evidenceReference],
        ]}
      />
    </div>
  )
}
