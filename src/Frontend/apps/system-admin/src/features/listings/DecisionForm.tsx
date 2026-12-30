import { zodResolver } from '@hookform/resolvers/zod'
import { ProblemDetailsError } from '@origin/api-client'
import { Field, Input } from '@origin/ui'
import { useForm, useWatch } from 'react-hook-form'
import { z } from 'zod'
import { api } from '../../shared/api'
import {
  DecisionChoices,
  ReasonField,
  reasonSchema,
  ReviewForm,
  type FormProps,
} from '../../shared/ReviewForm'
import { formatDate, today } from '../../shared/time'
import { countingIn, listingErrors } from './labels'
import { useListingDecision, type Listing, type Revision } from './queries'

const options = [
  {
    value: 'approved',
    name: 'อนุมัติ',
    description:
      'ผลนี้ไม่เผยแพร่สินค้า และไม่ได้หมายความว่าตรวจเอกสารสินค้าหรือเอกสารคำกล่าวอ้างแล้ว ฉบับก่อนหน้าที่อนุมัติไว้ยังใช้ได้ต่อ จนกว่าจะหมดอายุหรือถูกยกเลิก',
  },
  {
    value: 'correction_required',
    name: 'ให้แก้ไข',
    description: 'แบรนด์เห็นเหตุผล แล้วแก้แบบร่างและส่งฉบับใหม่ได้',
  },
  {
    value: 'rejected',
    name: 'ไม่ผ่าน',
    description: 'สินค้าไม่เข้าเงื่อนไข แบรนด์เห็นเหตุผล และยังส่งฉบับใหม่ได้',
  },
]

const dayInvalid = 'เลือกตั้งแต่วันนี้ จนถึงวันสุดท้ายที่อนุมัติได้'

const schemaFor = (latest: string, canApprove: boolean) =>
  z
    .object({
      decision: z.string({ error: 'เลือกผลการตรวจสอบ' }).min(1, 'เลือกผลการตรวจสอบ'),
      endsOn: z.string().optional(),
      reason: z.string().trim().optional(),
    })
    .superRefine(({ decision, endsOn = '', reason = '' }, context) => {
      if (decision === 'approved') {
        // The form keeps a choice that became impossible after it was made.
        if (!canApprove)
          context.addIssue({ code: 'custom', path: ['decision'], message: 'เลือกผลการตรวจสอบ' })
        else if (endsOn < today() || endsOn > latest)
          context.addIssue({ code: 'custom', path: ['endsOn'], message: dayInvalid })
        return
      }
      const problem = reasonSchema.safeParse(reason).error?.issues[0]
      if (decision && problem)
        context.addIssue({ code: 'custom', path: ['reason'], message: problem.message })
    })
type Values = z.infer<ReturnType<typeof schemaFor>>

/** Decides one submitted version. The server checks again whether it can be approved. */
export function DecisionForm({
  listing,
  revision,
  onSaved,
  ...props
}: {
  listing: Listing
  /** The version that the operator read when opening the form. */
  revision: Revision
} & FormProps) {
  const { brandId, productId, brandIsEligible, latestEndsOn, revisions } = listing
  const { id: revisionId, number, version } = revision
  const current = revisions.find(({ id }) => id === revisionId)
  const isOver = current?.status !== 'submitted'
  const retired = current?.retiredTerms.map(({ label }) => label) ?? []
  const obstacles = isOver
    ? []
    : [
        ...(brandIsEligible ? [] : ['แบรนด์ไม่มีผลอนุมัติสำหรับหมวดนี้ในตอนนี้']),
        ...(retired.length > 0 ? [`มีคำที่เลิกใช้แล้ว (${retired.join(', ')})`] : []),
      ]
  const counting = countingIn(listing).map((other) => `ฉบับที่ ${other.number}`)

  const form = useForm<Values>({
    resolver: zodResolver(schemaFor(latestEndsOn, obstacles.length === 0)),
    defaultValues: { decision: '', endsOn: latestEndsOn, reason: '' },
  })
  const { errors } = form.formState
  const decision = useWatch({ control: form.control, name: 'decision' })
  const save = useListingDecision(
    { brandId, productId },
    (values: Values) => {
      const isApproval = values.decision === 'approved'
      return api.post(
        '/api/v1/admin/brands/{brandId}/listings/{productId}/revisions/{revisionId}/decide',
        {
          path: { brandId, productId, revisionId },
          body: {
            version,
            decision: values.decision,
            reason: isApproval ? null : (values.reason ?? null),
            endsOn: isApproval ? (values.endsOn ?? null) : null,
          },
        },
      )
    },
    (values) =>
      onSaved(
        `บันทึกผลของฉบับที่ ${number} แล้ว: ${options.find(({ value }) => value === values.decision)?.name}`,
      ),
  )
  // The last possible day can have changed since the page was loaded.
  const isDayRefused = save.error instanceof ProblemDetailsError && !!save.error.fieldErrors.endsOn

  return (
    <ReviewForm
      {...props}
      title={`บันทึกผลของฉบับที่ ${number}`}
      action="บันทึกผล"
      form={form}
      decision={save}
      texts={listingErrors}
      isOver={isOver}
      confirm={(values) =>
        values.decision === 'rejected'
          ? {
              title: `ไม่ให้ฉบับที่ ${number} ผ่านใช่ไหม`,
              text: 'แบรนด์จะเห็นเหตุผล และเจ้าของจะได้รับแจ้ง ผลที่บันทึกแล้วแก้ไขไม่ได้ แต่แบรนด์ส่งฉบับใหม่ได้',
              action: 'ยืนยันไม่ผ่าน',
            }
          : undefined
      }
    >
      <DecisionChoices
        choices={options.map((option) =>
          option.value === 'approved' && obstacles.length > 0
            ? { ...option, obstacle: `ยังอนุมัติไม่ได้: ${obstacles.join(' และ')}` }
            : option,
        )}
        error={errors.decision?.message}
        field={form.register('decision')}
      />
      {decision === 'approved' && obstacles.length === 0 && (
        <>
          {counting.length > 0 && (
            <p>{counting.join(' และ')} ยังใช้ได้อยู่ หากไม่ควรใช้ต่อ ให้ยกเลิกผลอนุมัติแยกต่างหาก</p>
          )}
          <Field
            label={`วันสุดท้ายที่ผลอนุมัติใช้ได้ (ไม่เกิน ${formatDate(latestEndsOn)})`}
            error={errors.endsOn?.message ?? (isDayRefused ? dayInvalid : undefined)}
          >
            {(control) => (
              <Input
                {...control}
                {...form.register('endsOn')}
                type="date"
                min={today()}
                max={latestEndsOn}
                className="sm:w-48"
              />
            )}
          </Field>
        </>
      )}
      {!!decision && decision !== 'approved' && (
        <ReasonField
          reader="แบรนด์"
          error={errors.reason?.message}
          field={form.register('reason')}
        />
      )}
    </ReviewForm>
  )
}
