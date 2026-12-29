import { ErrorAlert } from '@origin/account'
import { zodResolver } from '@hookform/resolvers/zod'
import { ProblemDetailsError } from '@origin/api-client'
import { Button, CheckboxList, Field, FieldError, Input, Textarea } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useEffect, useId, useRef, useState, type ReactNode } from 'react'
import { Controller, useForm, useWatch } from 'react-hook-form'
import { api } from '../../shared/api'
import { FormActions } from '../../shared/Section'
import { changeSchema, type Action, type ChangeValues } from './change-schema'
import { statusOf, targetOf } from './decision'
import { activityName, formatDate, today } from './labels'
import { controlsQuery, stageControlsKey, type ActivityControl, type Controls } from './queries'
import { TargetStatus } from './TargetStatus'

const titles: Record<Action, string> = {
  approve: 'บันทึกการอนุมัติ',
  pause: 'หยุดชั่วคราว',
  reopen: 'เปิดอีกครั้ง',
  revoke: 'เพิกถอนการอนุมัติ',
}

function applies(action: Action, control: ActivityControl, brandId: string | null) {
  const target = targetOf(control, brandId)
  if (action === 'reopen') return !!target.pause
  if (action === 'revoke') return !!target.approval && !target.approval.revokedAt
  return true
}

function send(action: Action, seen: ActivityControl, brandId: string | null, values: ChangeValues) {
  const path = { activity: seen.activity }
  const { version } = targetOf(seen, brandId)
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
  brand,
  settings,
  onUnsaved,
  onSaved,
  onCancel,
}: {
  action: Action
  control: ActivityControl
  /** Without it, the change is for the whole activity. */
  brand?: { id: string; name: string }
  settings: Controls
  onUnsaved: (isUnsaved: boolean) => void
  onSaved: (message: string) => void
  onCancel: () => void
}) {
  const client = useQueryClient()
  const titleId = useId()
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])
  const brandId = brand?.id ?? null

  // What the operator saw when opening the form. A refresh in the background must not replace it, or the server
  // could not tell that someone else made a change in the meantime.
  const [seen, setSeen] = useState(control)
  const asksChannel = action === 'pause' && control.isCaseAccess
  const {
    register,
    handleSubmit,
    formState: { errors, isDirty },
    control: form,
  } = useForm<ChangeValues>({
    resolver: zodResolver(changeSchema(action, { asksChannel })),
    defaultValues: {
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
  useEffect(() => onUnsaved(isDirty), [onUnsaved, isDirty])
  const [gates, policyVersion, endsOn] = useWatch({
    control: form,
    name: ['gates', 'policyVersion', 'endsOn'],
  })

  const change = useMutation({
    mutationFn: (values: ChangeValues) => send(action, seen, brandId, values),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: stageControlsKey })
      const subject = [activityName(control.activity), ...(brand ? [brand.name] : [])].join(' · ')
      onSaved(`บันทึกแล้ว: ${titles[action]} – ${subject}`)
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
  const needsFounder = action === 'approve' || action === 'reopen'

  return (
    <form
      noValidate
      aria-labelledby={titleId}
      className="border-t"
      onSubmit={(event) =>
        void handleSubmit((values) => {
          if (canSend) change.mutate(values)
        })(event)
      }
    >
      <div className="max-w-2xl space-y-4 px-4 py-4">
        <h3 ref={heading} id={titleId} tabIndex={-1} className="font-semibold break-words">
          {titles[action]}
          {brand && ` – ${brand.name}`}
        </h3>
        <Consequence action={action} control={control} brandId={brandId} />
        <ErrorAlert error={change.error} />

        {action === 'approve' && (
          <>
            <Choices legend="เงื่อนไขที่ผ่านแล้ว" error={errors.gates?.message}>
              <Controller
                control={form}
                name="gates"
                render={({ field }) => (
                  <CheckboxList
                    ref={field.ref}
                    value={field.value}
                    onChange={field.onChange}
                    options={['L1', 'L2'].map((gate) => ({ value: gate, label: gate }))}
                    className="flex flex-wrap gap-x-5"
                  />
                )}
              />
            </Choices>
            <div className="grid items-start gap-4 sm:grid-cols-2">
              <Field label="เวอร์ชันของนโยบาย" error={errors.policyVersion?.message}>
                {(field) => <Input {...field} {...register('policyVersion')} autoComplete="off" />}
              </Field>
              <Field label="วันสุดท้ายที่มีผล (ไม่บังคับ)" error={errors.endsOn?.message}>
                {(field) => <Input {...field} {...register('endsOn')} type="date" min={today()} />}
              </Field>
            </div>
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
          <fieldset className="space-y-3">
            <legend className="font-semibold">การอนุมัติจากผู้ก่อตั้ง</legend>
            <p className="text-sm text-muted-foreground">
              ระบบบันทึกตามที่กรอก และตรวจสอบไม่ได้ว่าผู้ก่อตั้งอนุมัติจริง
            </p>
            <div className="grid items-start gap-4 sm:grid-cols-2">
              <Field label="ชื่อผู้ก่อตั้ง" error={errors.founderName?.message}>
                {(field) => <Input {...field} {...register('founderName')} autoComplete="off" />}
              </Field>
              <Field label="วันที่อนุมัติ" error={errors.authorizedOn?.message}>
                {(field) => (
                  <Input {...field} {...register('authorizedOn')} type="date" max={today()} />
                )}
              </Field>
            </div>
            <Field label="ที่เก็บหลักฐาน" error={errors.evidenceReference?.message}>
              {(field) => (
                <Input {...field} {...register('evidenceReference')} autoComplete="off" />
              )}
            </Field>
          </fieldset>
        )}

        {canSend ? (
          <Outcome
            action={action}
            control={control}
            brandId={brandId}
            settings={settings}
            approval={{ gates, policyVersion, endsOn }}
          />
        ) : (
          <p className="font-medium">สถานะล่าสุดไม่ต้องทำรายการนี้แล้ว ปิดแบบฟอร์มเพื่อเลือกรายการอื่น</p>
        )}
      </div>
      <FormActions note={isDirty ? 'ยังไม่ได้บันทึก' : ''}>
        <Button variant="quiet" onClick={onCancel}>
          ยกเลิก
        </Button>
        <Button type="submit" loading={change.isPending} disabled={!canSend}>
          ยืนยัน{titles[action]}
        </Button>
      </FormActions>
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
  const isWhole = brandId === null
  const lines: Record<Action, (string | false | null)[]> = {
    approve: [
      !isWhole && control.status !== 'approved' && 'มีผลกับแบรนด์นี้แม้ทั้งกิจกรรมยังไม่ได้รับอนุมัติ',
      (control.pause || targetOf(control, brandId).pause) && 'กิจกรรมจะยังหยุดอยู่จนกว่าจะเปิดอีกครั้ง',
    ],
    pause: [
      'มีผลทันที และแจ้งผู้ดูแลระบบทุกคน',
      isWhole &&
        control.hasBrandScope &&
        'หยุดทุกแบรนด์ในกิจกรรมนี้ หากต้องการหยุดแบรนด์เดียว ให้เลือกจากหมวดแบรนด์',
    ],
    reopen: [
      'ยกเลิกการหยุดเท่านั้น กิจกรรมจะทำงานได้เมื่อการอนุมัติเดิมยังมีผล',
      !isWhole && control.pause && 'ทั้งกิจกรรมยังหยุดอยู่ แบรนด์นี้จึงจะยังทำงานไม่ได้',
    ],
    revoke: [
      isWhole && control.hasBrandScope && 'การอนุมัติของทุกแบรนด์ในกิจกรรมนี้จะถูกเพิกถอนด้วย',
      !isWhole &&
        control.status === 'approved' &&
        'ทั้งกิจกรรมได้รับอนุมัติอยู่ แบรนด์นี้จึงยังทำงานได้ หากต้องการหยุดแบรนด์นี้ ให้ใช้หยุดชั่วคราว',
    ],
  }
  return lines[action].map((line) => line && <p key={line}>{line}</p>)
}

/** The state now beside the state after saving, so that both can be checked before confirming. */
function Outcome({
  action,
  control,
  brandId,
  settings,
  approval,
}: {
  action: Action
  control: ActivityControl
  brandId: string | null
  settings: Controls
  approval: Pick<ChangeValues, 'gates' | 'policyVersion' | 'endsOn'>
}) {
  const target = targetOf(control, brandId)
  const changed = { approval: target.approval, pause: target.pause }
  const after = {
    approve: {
      ...changed,
      approval: {
        environment: settings.environment ?? '',
        recoveryPeriod: settings.recoveryPeriod ?? '',
        endsOn: approval.endsOn || null,
        revokedAt: null,
      },
    },
    pause: { ...changed, pause: { reason: '', alternateChannel: null, pausedAt: '' } },
    reopen: { ...changed, pause: null },
    revoke: {
      ...changed,
      approval: target.approval && { ...target.approval, revokedAt: 'now' },
    },
  }[action]
  const status = (state: typeof after | typeof target) =>
    brandId === null ? statusOf(state, null, settings) : statusOf(control, state, settings)

  const old = target.approval
  const lastDay = (value: string | null) => (value ? formatDate(value) : 'ไม่กำหนด')
  const rows: [label: string, before: ReactNode, after: ReactNode][] = [
    [
      'สถานะ',
      <TargetStatus key="before" status={status(target)} />,
      <TargetStatus key="after" status={status(after)} />,
    ],
    ...(action === 'approve'
      ? ([
          ['เงื่อนไขที่ผ่านแล้ว', old?.gates.join(', ') ?? '–', gatesText(approval.gates)],
          ['เวอร์ชันของนโยบาย', old?.policyVersion ?? '–', approval.policyVersion.trim() || notGiven],
          ['วันสุดท้ายที่มีผล', old ? lastDay(old.endsOn) : '–', lastDay(approval.endsOn)],
        ] satisfies [string, ReactNode, ReactNode][])
      : []),
  ]
  return (
    <section aria-label="สิ่งที่จะเปลี่ยน" className="rounded-thumb border bg-card px-3 py-2">
      <dl className="space-y-1.5">
        {rows.map(([label, from, to]) => (
          <div key={label} className="grid gap-x-4 sm:grid-cols-[9rem_minmax(0,1fr)]">
            <dt className="text-muted-foreground">{label}</dt>
            <dd className="flex min-w-0 flex-wrap items-center gap-x-2 gap-y-1 wrap-anywhere">
              <span className="sr-only">ตอนนี้</span>
              {from}
              <span aria-hidden>→</span>
              <span className="sr-only">หลังบันทึก</span>
              <span className="font-medium">{to}</span>
            </dd>
          </div>
        ))}
      </dl>
    </section>
  )
}

const notGiven = 'ยังไม่ได้กรอก'
const gatesText = (gates: string[]) => [...gates].sort().join(', ') || 'ยังไม่ได้เลือก'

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
    <fieldset className="space-y-1" aria-describedby={error ? errorId : undefined}>
      <legend className="font-medium">{legend}</legend>
      <div className="flex flex-wrap gap-x-5">{children}</div>
      {error && <FieldError id={errorId}>{error}</FieldError>}
    </fieldset>
  )
}
