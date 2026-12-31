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
import { isUnchanged, listingErrors } from './labels'
import { useListingDecision, type Listing, type Revision } from './queries'

const names: Record<string, string> = { passed: 'ผ่าน', refused: 'ไม่ผ่าน' }

const schemaFor = (canPass: boolean) =>
  z
    .object({
      decision: z.string({ error: 'เลือกผลการตรวจสอบ' }).min(1, 'เลือกผลการตรวจสอบ'),
      reason: z.string().trim().optional(),
    })
    .superRefine(({ decision, reason = '' }, context) => {
      if (decision === 'passed') {
        // The form keeps a choice that became impossible after it was made.
        if (!canPass)
          context.addIssue({ code: 'custom', path: ['decision'], message: 'เลือกผลการตรวจสอบ' })
        return
      }
      const problem = reasonSchema.safeParse(reason).error?.issues[0]
      if (decision && problem)
        context.addIssue({ code: 'custom', path: ['reason'], message: problem.message })
    })
type Values = z.infer<ReturnType<typeof schemaFor>>

/** Decides one version in review. The server checks again whether it can pass. */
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
  const { brandId, productId, brandIsEligible, revisions } = listing
  const { id: revisionId, number, version, reviewCause } = revision
  const isOver = !isUnchanged(revision, listing)
  const retired =
    revisions.find(({ id }) => id === revisionId)?.retiredTerms.map(({ label }) => label) ?? []
  const obstacles = isOver
    ? []
    : [
        ...(brandIsEligible ? [] : ['แบรนด์ไม่มีผลอนุมัติสำหรับหมวดนี้ในตอนนี้ หรือถูกระงับอยู่']),
        ...(retired.length > 0 ? [`มีคำที่เลิกใช้แล้ว (${retired.join(', ')})`] : []),
      ]

  const form = useForm<Values>({
    resolver: zodResolver(schemaFor(obstacles.length === 0)),
    defaultValues: { decision: '', reason: '' },
  })
  const { errors } = form.formState
  const decision = useWatch({ control: form.control, name: 'decision' })
  const save = useListingDecision(
    { brandId, productId },
    (values: Values) =>
      api.post(
        '/api/v1/admin/brands/{brandId}/listings/{productId}/revisions/{revisionId}/decide',
        {
          path: { brandId, productId, revisionId },
          body: {
            version,
            decision: values.decision,
            // Text that was typed before choosing to pass is not sent.
            reason: values.decision === 'refused' ? (values.reason ?? null) : null,
          },
        },
      ),
    (values) => onSaved(`บันทึกผลของฉบับที่ ${number} แล้ว: ${names[values.decision]}`),
  )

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
        values.decision === 'refused'
          ? {
              title: `ไม่ให้ฉบับที่ ${number} ผ่านใช่ไหม`,
              text: 'สินค้านี้จะยังถูกซ่อน แบรนด์จะเห็นเหตุผล และเจ้าของจะได้รับแจ้ง ผลที่บันทึกแล้วแก้ไขไม่ได้ แต่แบรนด์เผยแพร่ฉบับใหม่ให้ตรวจสอบได้',
              action: 'ยืนยันไม่ผ่าน',
            }
          : undefined
      }
    >
      <DecisionChoices
        choices={[
          {
            value: 'passed',
            name: 'ผ่าน',
            description: [
              'สินค้าเผยแพร่ทันที และฉบับต่อไปของสินค้านี้เผยแพร่ได้โดยไม่ต้องรอตรวจสอบ',
              ...(reviewCause === 'first_product' ? ['สินค้าใหม่ของแบรนด์นี้ก็ไม่ต้องรอตรวจสอบเช่นกัน'] : []),
              'ผลนี้ไม่ได้หมายความว่าตรวจเอกสารสินค้าหรือเอกสารคำกล่าวอ้างแล้ว',
            ].join(' '),
            obstacle: obstacles.length > 0 ? `ยังให้ผ่านไม่ได้: ${obstacles.join(' และ')}` : undefined,
          },
          {
            value: 'refused',
            name: 'ไม่ผ่าน',
            description: 'สินค้ายังถูกซ่อน แบรนด์เห็นเหตุผล แก้แบบร่าง แล้วเผยแพร่ฉบับใหม่ให้ตรวจสอบได้',
          },
        ]}
        error={errors.decision?.message}
        field={form.register('decision')}
      />
      {decision === 'refused' && (
        <ReasonField
          reader="แบรนด์"
          error={errors.reason?.message}
          field={form.register('reason')}
        />
      )}
    </ReviewForm>
  )
}
