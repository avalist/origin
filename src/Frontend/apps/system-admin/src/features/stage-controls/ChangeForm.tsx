import { ErrorAlert } from '@origin/account'
import { zodResolver } from '@hookform/resolvers/zod'
import { ProblemDetailsError } from '@origin/api-client'
import { Button, Field, Input, Textarea } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useEffect, useId, useRef, useState, type ReactNode } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { api } from '../../shared/api'
import { changeSchema, type Action, type ChangeValues } from './change-schema'
import { activityName, today } from './labels'
import { controlsQuery, stageControlsKey, type ActivityControl } from './queries'

const titles: Record<Action, string> = {
  approve: 'บันทึกการอนุมัติ',
  pause: 'หยุดชั่วคราว',
  reopen: 'เปิดอีกครั้ง',
  revoke: 'เพิกถอนการอนุมัติ',
}

/** The activity itself, or one of its brands. A brand without a record has nothing saved yet. */
const targetOf = (control: ActivityControl, brandId: string | null) =>
  brandId === null ? control : control.brands.find((brand) => brand.brandId === brandId)

function applies(action: Action, control: ActivityControl, brandId: string | null) {
  const target = targetOf(control, brandId)
  if (action === 'reopen') return !!target?.pause
  if (action === 'revoke') return !!target?.approval && !target.approval.revokedAt
  return true
}

function send(action: Action, seen: ActivityControl, brandId: string | null, values: ChangeValues) {
  const path = { activity: seen.activity }
  const version = targetOf(seen, brandId)?.version ?? 0
  const { reason, founderName, authorizedOn, evidenceReference } = values
  switch (action) {
    case 'approve':
      return api.post('/api/v1/admin/stage-controls/{activity}/approve', {
        path,
        body: {
          brandId,
          version,
          gates: values.gates,
          policyVersion: values.policyVersion,
          founderName,
          authorizedOn,
          evidenceReference,
          endsOn: values.endsOn || null,
        },
      })
    case 'pause':
      return api.post('/api/v1/admin/stage-controls/{activity}/pause', {
        path,
        body: { brandId, reason, alternateChannel: values.alternateChannel || null },
      })
    case 'reopen':
      return api.post('/api/v1/admin/stage-controls/{activity}/reopen', {
        path,
        body: { brandId, version, reason, founderName, authorizedOn, evidenceReference },
      })
    case 'revoke':
      return api.post('/api/v1/admin/stage-controls/{activity}/revoke', {
        path,
        body: { brandId, version, reason },
      })
  }
}

export function ChangeForm({
  action,
  control,
  brandId,
  onSaved,
  onCancel,
}: {
  action: Action
  control: ActivityControl
  /** Null for the whole activity. */
  brandId: string | null
  onSaved: (message: string) => void
  onCancel: () => void
}) {
  const client = useQueryClient()
  const titleId = useId()
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])

  // What the operator saw when opening the form. A refresh in the background must not replace it, or the server
  // could not tell that someone else made a change in the meantime.
  const [seen, setSeen] = useState(control)
  const asksScope =
    control.hasBrandScope && brandId === null && (action === 'approve' || action === 'pause')
  const asksChannel = action === 'pause' && control.isCaseAccess
  const {
    register,
    handleSubmit,
    formState: { errors },
    control: form,
  } = useForm<ChangeValues>({
    resolver: zodResolver(changeSchema(action, { asksScope, asksChannel })),
    defaultValues: {
      // Pausing everything is the safe choice. An approval has no default, because it opens something.
      scope: asksScope && action === 'pause' ? 'activity' : '',
      brandId: '',
      reason: '',
      alternateChannel: '',
      gates: [],
      policyVersion: '',
      founderName: '',
      authorizedOn: '',
      evidenceReference: '',
      endsOn: '',
    },
  })
  const scope = useWatch({ control: form, name: 'scope' })

  const change = useMutation({
    mutationFn: (values: ChangeValues) =>
      send(action, seen, values.scope === 'brand' ? values.brandId.toLowerCase() : brandId, values),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: stageControlsKey })
      onSaved(`บันทึกแล้ว: ${titles[action]} – ${activityName(control.activity)}`)
    },
    // Without an answer the change may have been saved, so the status is read again after every failure.
    onError: async (error) => {
      await client.invalidateQueries({ queryKey: stageControlsKey })
      if (!(error instanceof ProblemDetailsError && error.code === 'stage_changed')) return
      const latest = client
        .getQueryData(controlsQuery.queryKey)
        ?.activities.find((item) => item.activity === control.activity)
      if (latest) setSeen(latest)
    },
  })

  const canSend = applies(action, seen, brandId)
  const brandName = control.brands.find((brand) => brand.brandId === brandId)?.brandName
  const needsFounder = action === 'approve' || action === 'reopen'

  return (
    <form
      noValidate
      aria-labelledby={titleId}
      className="space-y-5 rounded-plate border bg-background p-5"
      onSubmit={(event) =>
        void handleSubmit((values) => {
          if (canSend) change.mutate(values)
        })(event)
      }
    >
      <h3 ref={heading} id={titleId} tabIndex={-1} className="font-semibold">
        {titles[action]}
        {brandId && (
          <span className="block text-sm break-all">
            แบรนด์ {brandName ? `${brandName} (${brandId})` : brandId}
          </span>
        )}
      </h3>
      <Consequence action={action} control={control} brandId={brandId} />
      <ErrorAlert error={change.error} />

      {asksScope && (
        <Choices legend="ขอบเขต" error={errors.scope?.message}>
          <label className="flex items-center gap-3">
            <input type="radio" value="activity" {...register('scope')} className="size-5" />
            ทั้งกิจกรรม ทุกแบรนด์
          </label>
          <label className="flex items-center gap-3">
            <input type="radio" value="brand" {...register('scope')} className="size-5" />
            แบรนด์เดียว
          </label>
        </Choices>
      )}
      {scope === 'brand' && (
        <Field label="รหัสแบรนด์" error={errors.brandId?.message}>
          {(field) => <Input {...field} {...register('brandId')} autoComplete="off" />}
        </Field>
      )}

      {action === 'approve' && (
        <>
          <Choices legend="เงื่อนไขที่ผ่านแล้ว" error={errors.gates?.message}>
            {['L1', 'L2'].map((gate) => (
              <label key={gate} className="flex items-center gap-3">
                <input type="checkbox" value={gate} {...register('gates')} className="size-5" />
                {gate}
              </label>
            ))}
          </Choices>
          <Field label="เวอร์ชันของนโยบาย" error={errors.policyVersion?.message}>
            {(field) => <Input {...field} {...register('policyVersion')} autoComplete="off" />}
          </Field>
          <Field label="วันสุดท้ายที่มีผล (ไม่บังคับ)" error={errors.endsOn?.message}>
            {(field) => <Input {...field} {...register('endsOn')} type="date" min={today()} />}
          </Field>
        </>
      )}

      {action !== 'approve' && (
        <Field label="เหตุผล (10 ถึง 300 ตัวอักษร)" error={errors.reason?.message}>
          {(field) => <Textarea {...field} {...register('reason')} />}
        </Field>
      )}
      {asksChannel && (
        <Field label="ช่องทางอื่นที่ปลอดภัยสำหรับผู้ที่มีเรื่องค้างอยู่" error={errors.alternateChannel?.message}>
          {(field) => <Textarea {...field} {...register('alternateChannel')} />}
        </Field>
      )}

      {needsFounder && (
        <fieldset className="space-y-4">
          <legend className="font-semibold">การอนุมัติจากผู้ก่อตั้ง</legend>
          <p className="text-sm text-muted-foreground">
            ระบบบันทึกตามที่กรอก และตรวจสอบไม่ได้ว่าผู้ก่อตั้งอนุมัติจริง
          </p>
          <Field label="ชื่อผู้ก่อตั้ง" error={errors.founderName?.message}>
            {(field) => <Input {...field} {...register('founderName')} autoComplete="off" />}
          </Field>
          <Field label="วันที่อนุมัติ" error={errors.authorizedOn?.message}>
            {(field) => (
              <Input {...field} {...register('authorizedOn')} type="date" max={today()} />
            )}
          </Field>
          <Field label="ที่เก็บหลักฐาน" error={errors.evidenceReference?.message}>
            {(field) => <Input {...field} {...register('evidenceReference')} autoComplete="off" />}
          </Field>
        </fieldset>
      )}

      {!canSend && (
        <p className="font-medium">สถานะล่าสุดไม่ต้องทำรายการนี้แล้ว ปิดแบบฟอร์มเพื่อเลือกรายการอื่น</p>
      )}
      <div className="flex flex-wrap gap-3">
        <Button type="submit" loading={change.isPending} disabled={!canSend}>
          ยืนยัน{titles[action]}
        </Button>
        <Button variant="quiet" onClick={onCancel}>
          ยกเลิก
        </Button>
      </div>
    </form>
  )
}

/** What the change does beyond its name. */
function Consequence({
  action,
  control,
  brandId,
}: {
  action: Action
  control: ActivityControl
  brandId: string | null
}) {
  if (action === 'pause') return <p>มีผลทันที และแจ้งผู้ดูแลระบบทุกคน</p>
  if (action === 'reopen') return <p>ยกเลิกการหยุดเท่านั้น กิจกรรมจะทำงานได้เมื่อการอนุมัติเดิมยังมีผล</p>
  if (action === 'revoke' && brandId === null && control.hasBrandScope)
    return <p>การอนุมัติของทุกแบรนด์ในกิจกรรมนี้จะถูกเพิกถอนด้วย</p>
  if (action === 'approve' && (control.pause || targetOf(control, brandId)?.pause))
    return <p>กิจกรรมจะยังหยุดอยู่จนกว่าจะเปิดอีกครั้ง</p>
  return null
}

function Choices({
  legend,
  error,
  children,
}: {
  legend: string
  error?: string
  children: ReactNode
}) {
  const errorId = useId()
  return (
    <fieldset className="space-y-2" aria-describedby={error ? errorId : undefined}>
      <legend className="font-medium">{legend}</legend>
      {children}
      {error && (
        <p id={errorId} className="font-medium">
          <span aria-hidden>! </span>
          {error}
        </p>
      )}
    </fieldset>
  )
}
