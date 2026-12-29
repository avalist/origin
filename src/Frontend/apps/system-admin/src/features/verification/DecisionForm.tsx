import { zodResolver } from '@hookform/resolvers/zod'
import { ProblemDetailsError } from '@origin/api-client'
import { Field, FieldError, Input } from '@origin/ui'
import { useId } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { z } from 'zod'
import { api } from '../../shared/api'
import { today } from '../../shared/time'
import { detailText } from './labels'
import { useDecision, type Submission, type Verification } from './queries'
import { ReasonField, reasonSchema, ReviewForm, type FormProps } from './ReviewForm'

const options = [
  { value: 'approved', name: 'อนุมัติ', description: 'ข้อมูลและขอบเขตของฉบับนี้มีผลทันที' },
  {
    value: 'correction_required',
    name: 'ให้แก้ไข',
    description: 'เจ้าของเห็นเหตุผล แล้วแก้และส่งฉบับใหม่ได้',
  },
  { value: 'rejected', name: 'ไม่ผ่าน', description: 'แบรนด์ไม่เข้าเงื่อนไข เจ้าของเห็นเหตุผล' },
]

const dayInvalid = 'เลือกตั้งแต่วันนี้ จนถึงวันสุดท้ายที่อนุมัติได้'

const schemaUntil = (latest: string) =>
  z
    .object({
      // A choice that is not possible any more counts as none.
      decision: z.string({ error: 'เลือกผลการตรวจสอบ' }).min(1, 'เลือกผลการตรวจสอบ'),
      endsOn: z.string().optional(),
      reason: z.string().trim().optional(),
    })
    .superRefine(({ decision, endsOn = '', reason = '' }, context) => {
      if (decision === 'approved') {
        if (endsOn < today() || endsOn > latest)
          context.addIssue({ code: 'custom', path: ['endsOn'], message: dayInvalid })
        return
      }
      const problem = reasonSchema.safeParse(reason).error?.issues[0]
      if (decision && problem)
        context.addIssue({ code: 'custom', path: ['reason'], message: problem.message })
    })
type Values = z.infer<ReturnType<typeof schemaUntil>>

/** Decides one submitted version. The server checks again whether it can be approved. */
export function DecisionForm({
  brandId,
  submission,
  verification,
  onSaved,
  ...props
}: {
  /** The version that the operator read when opening the form. */
  submission: Submission
  verification: Verification
} & FormProps) {
  const { id, number, version, details } = submission
  const { agreement, approvedNumber, submissions } = verification
  const current = submissions.find((other) => other.id === id)
  const isOver = current?.status !== 'submitted'
  const latest = current?.latestEndsOn ?? ''
  const obstacles = isOver
    ? []
    : [
        ...(agreement.acceptedAt
          ? []
          : [`เจ้าของยังไม่ได้ยอมรับข้อตกลงฉบับปัจจุบัน (ฉบับที่ ${agreement.currentVersion})`]),
        ...(latest ? [] : ['เอกสารที่ต้องใช้หมดอายุหลังจากแบรนด์ส่งข้อมูล']),
      ]

  const form = useForm<Values>({
    resolver: zodResolver(schemaUntil(latest)),
    defaultValues: { decision: '', endsOn: latest, reason: '' },
  })
  const { errors } = form.formState
  const decision = useWatch({ control: form.control, name: 'decision' })
  const save = useDecision(
    brandId,
    (values: Values) => {
      const isApproval = values.decision === 'approved'
      return api.post('/api/v1/admin/brands/{id}/verification/submissions/{submissionId}/decide', {
        path: { id: brandId, submissionId: id },
        body: {
          version,
          decision: values.decision,
          reason: isApproval ? null : (values.reason ?? null),
          endsOn: isApproval ? (values.endsOn ?? null) : null,
        },
      })
    },
    (values) =>
      onSaved(
        `บันทึกผลของฉบับที่ ${number} แล้ว: ${options.find(({ value }) => value === values.decision)?.name}`,
      ),
  )
  // The last possible day can have changed since the page was loaded.
  const isDayRefused = save.error instanceof ProblemDetailsError && !!save.error.fieldErrors.endsOn
  const choicesId = useId()

  return (
    <ReviewForm
      {...props}
      title={`บันทึกผลของฉบับที่ ${number}`}
      action="บันทึกผล"
      form={form}
      decision={save}
      isOver={isOver}
      confirm={(values) =>
        values.decision === 'rejected'
          ? {
              title: `ไม่ให้ฉบับที่ ${number} ผ่านใช่ไหม`,
              text: 'เจ้าของแบรนด์จะได้รับแจ้งและเห็นเหตุผล ผลที่บันทึกแล้วแก้ไขไม่ได้ แต่เจ้าของส่งฉบับใหม่ได้',
              action: 'ยืนยันไม่ผ่าน',
            }
          : undefined
      }
    >
      <fieldset
        className="space-y-1"
        aria-describedby={errors.decision ? `${choicesId}-error` : undefined}
      >
        <legend className="font-medium">ผลการตรวจสอบ</legend>
        {options.map(({ value, name, description }) => {
          const isBlocked = value === 'approved' && obstacles.length > 0
          return (
            <label
              key={value}
              className="flex min-h-9 items-start gap-2.5 py-1.5 pointer-coarse:min-h-11"
            >
              <input
                type="radio"
                value={value}
                disabled={isBlocked}
                className="mt-1 size-4 shrink-0"
                {...form.register('decision')}
              />
              <span className="min-w-0">
                {name}{' '}
                <span className="block text-sm text-muted-foreground">
                  {isBlocked ? `ยังอนุมัติไม่ได้: ${obstacles.join(' และ')}` : description}
                </span>
              </span>
            </label>
          )
        })}
        {errors.decision && (
          <FieldError id={`${choicesId}-error`}>{errors.decision.message ?? ''}</FieldError>
        )}
      </fieldset>
      {decision === 'approved' && (
        <>
          <p>
            ขอบเขตที่จะอนุมัติ: {detailText('categories', details)} ({detailText('roles', details)})
            {approvedNumber !== null && ` ฉบับนี้จะแทนที่ฉบับที่ ${approvedNumber}`}{' '}
            ผลนี้ไม่ได้อนุมัติสินค้าหรือแคมเปญใด
          </p>
          <Field
            label="วันสุดท้ายที่ผลอนุมัติใช้ได้"
            error={errors.endsOn?.message ?? (isDayRefused ? dayInvalid : undefined)}
          >
            {(control) => (
              <Input
                {...control}
                {...form.register('endsOn')}
                type="date"
                min={today()}
                max={latest}
                className="sm:w-48"
              />
            )}
          </Field>
        </>
      )}
      {!!decision && decision !== 'approved' && (
        <ReasonField error={errors.reason?.message} field={form.register('reason')} />
      )}
    </ReviewForm>
  )
}
