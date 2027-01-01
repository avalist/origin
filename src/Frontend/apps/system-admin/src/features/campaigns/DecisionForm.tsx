import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { z } from 'zod'
import {
  DecisionChoices,
  ReasonField,
  reasonSchema,
  ReviewForm,
  type FormProps,
} from '../../shared/ReviewForm'
import { campaignErrors, decisionName, problemText, productTitle } from './labels'
import { useCampaignDecision, type Campaign } from './queries'

const schemaFor = (canApprove: boolean) =>
  z
    .object({
      decision: z.string({ error: 'เลือกผลการตรวจสอบ' }).min(1, 'เลือกผลการตรวจสอบ'),
      reason: z.string().trim().optional(),
    })
    .superRefine(({ decision, reason = '' }, context) => {
      if (decision === 'approved') {
        // The form keeps a choice that became impossible after it was made.
        if (!canApprove)
          context.addIssue({ code: 'custom', path: ['decision'], message: 'เลือกผลการตรวจสอบ' })
        return
      }
      const problem = reasonSchema.safeParse(reason).error?.issues[0]
      if (decision && problem)
        context.addIssue({ code: 'custom', path: ['reason'], message: problem.message })
    })
type Values = z.infer<ReturnType<typeof schemaFor>>

/** Decides one request. An approval counts only for what the operator saw when opening the form. */
export function DecisionForm({
  campaign,
  seen,
  onSaved,
  ...props
}: {
  /** What the server holds now. */
  campaign: Campaign
  seen: Campaign
} & FormProps) {
  const isOver = campaign.status !== 'submitted' || campaign.version !== seen.version
  const changed = campaign.products.filter(
    ({ id, revisionId }) =>
      revisionId && seen.products.find((product) => product.id === id)?.revisionId !== revisionId,
  )
  const obstacles = isOver
    ? []
    : [
        ...campaign.problems.map((problem) => problemText(problem, campaign)),
        ...changed.map(
          (product) =>
            `สินค้า ${productTitle(product)} เปลี่ยนไปหลังจากเปิดแบบฟอร์มนี้ ปิดแบบฟอร์มแล้วดูตัวอย่างอีกครั้งก่อน`,
        ),
      ]

  const form = useForm<Values>({
    resolver: zodResolver(schemaFor(obstacles.length === 0)),
    defaultValues: { decision: '', reason: '' },
  })
  const { errors } = form.formState
  const decision = useWatch({ control: form.control, name: 'decision' })
  const save = useCampaignDecision(
    campaign,
    ({ decision, reason }: Values) =>
      decision === 'approved'
        ? {
            version: seen.version,
            decision,
            products: seen.products.flatMap(({ id, revisionId }) =>
              revisionId ? [{ id, revisionId }] : [],
            ),
          }
        : { version: seen.version, decision, reason: reason ?? null },
    (values) => onSaved(`บันทึกผลแล้ว: ${decisionName(values.decision)}`),
  )

  return (
    <ReviewForm
      {...props}
      title="บันทึกผลการตรวจสอบ"
      action="บันทึกผล"
      form={form}
      decision={save}
      texts={campaignErrors}
      isOver={isOver}
      overText="คำขอนี้เปลี่ยนไปหรือไม่รอผลแล้ว"
      confirm={(values) =>
        values.decision === 'refused'
          ? {
              title: 'ไม่อนุมัติแคมเปญนี้ใช่ไหม',
              text: 'คำขอนี้จะจบลงและเปิดใหม่ไม่ได้ เจ้าของแบรนด์จะเห็นเหตุผล หากให้แก้แล้วส่งใหม่ได้ เลือกขอให้แก้ไขแทน',
              action: 'ยืนยันไม่อนุมัติ',
            }
          : undefined
      }
    >
      <DecisionChoices
        choices={[
          {
            value: 'approved',
            name: decisionName('approved'),
            description: 'ใช้กับเนื้อหาและสินค้าฉบับที่เห็นในหน้านี้เท่านั้น',
            obstacle: obstacles.length > 0 ? `ยังอนุมัติไม่ได้: ${obstacles.join(' และ')}` : undefined,
          },
          {
            value: 'returned',
            name: decisionName('returned'),
            description: 'เจ้าของแบรนด์เห็นเหตุผล แก้คำขอ แล้วส่งใหม่ได้',
          },
          {
            value: 'refused',
            name: decisionName('refused'),
            description: 'คำขอนี้จบลง เจ้าของแบรนด์เห็นเหตุผล แต่แก้หรือส่งคำขอนี้อีกไม่ได้',
          },
        ]}
        error={errors.decision?.message}
        field={form.register('decision')}
      />
      {(decision === 'returned' || decision === 'refused') && (
        <ReasonField error={errors.reason?.message} field={form.register('reason')} />
      )}
    </ReviewForm>
  )
}
