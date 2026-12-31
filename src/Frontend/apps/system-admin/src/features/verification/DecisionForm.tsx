import { zodResolver } from '@hookform/resolvers/zod'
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
import { detailText, reviewErrors } from './labels'
import { useDecision, type Submission, type Verification } from './queries'

const options = [
  { value: 'approved', name: 'อนุมัติ', description: 'ข้อมูลและขอบเขตของฉบับนี้มีผลทันที' },
  {
    value: 'correction_required',
    name: 'ให้แก้ไข',
    description: 'เจ้าของเห็นเหตุผล แล้วแก้และส่งฉบับใหม่ได้',
  },
  { value: 'rejected', name: 'ไม่ผ่าน', description: 'แบรนด์ไม่เข้าเงื่อนไข เจ้าของเห็นเหตุผล' },
]

const schema = z
  .object({
    // A choice that is not possible any more counts as none.
    decision: z.string({ error: 'เลือกผลการตรวจสอบ' }).min(1, 'เลือกผลการตรวจสอบ'),
    reason: z.string().trim().optional(),
  })
  .superRefine(({ decision, reason = '' }, context) => {
    if (decision === 'approved') return
    const problem = reasonSchema.safeParse(reason).error?.issues[0]
    if (decision && problem)
      context.addIssue({ code: 'custom', path: ['reason'], message: problem.message })
  })
type Values = z.infer<typeof schema>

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
  const { id, number, version, details, documents } = submission
  const { agreement, approvedNumber, submissions } = verification
  const current = submissions.find((other) => other.id === id)
  const isOver = current?.status !== 'submitted'
  const obstacle =
    isOver || agreement.acceptedAt
      ? undefined
      : `ยังอนุมัติไม่ได้: เจ้าของยังไม่ได้ยอมรับข้อตกลงฉบับปัจจุบัน (ฉบับที่ ${agreement.currentVersion})`

  const form = useForm<Values>({
    resolver: zodResolver(schema),
    defaultValues: { decision: '', reason: '' },
  })
  const { errors } = form.formState
  const decision = useWatch({ control: form.control, name: 'decision' })
  const save = useDecision(
    brandId,
    (values: Values) =>
      api.post('/api/v1/admin/brands/{id}/verification/submissions/{submissionId}/decide', {
        path: { id: brandId, submissionId: id },
        body: {
          version,
          decision: values.decision,
          reason: values.decision === 'approved' ? null : (values.reason ?? null),
        },
      }),
    (values) =>
      onSaved(
        `บันทึกผลของฉบับที่ ${number} แล้ว: ${options.find(({ value }) => value === values.decision)?.name}`,
      ),
  )

  return (
    <ReviewForm
      {...props}
      title={`บันทึกผลของฉบับที่ ${number}`}
      action="บันทึกผล"
      form={form}
      decision={save}
      texts={reviewErrors}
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
      <DecisionChoices
        choices={options.map((option) =>
          option.value === 'approved' ? { ...option, obstacle } : option,
        )}
        error={errors.decision?.message}
        field={form.register('decision')}
      />
      {decision === 'approved' && (
        <p>
          ขอบเขตที่จะอนุมัติ: {detailText('categories', details)} ({detailText('roles', details)})
          {approvedNumber !== null && ` ฉบับนี้จะแทนที่ฉบับที่ ${approvedNumber}`} ผลอนุมัติไม่มีวันสิ้นสุด
          และไม่ได้อนุมัติสินค้าหรือแคมเปญใด
          {documents.length === 0 && ' ฉบับนี้ไม่มีเอกสารแนบ แต่อนุมัติได้'}
        </p>
      )}
      {!!decision && decision !== 'approved' && (
        <ReasonField error={errors.reason?.message} field={form.register('reason')} />
      )}
    </ReviewForm>
  )
}
