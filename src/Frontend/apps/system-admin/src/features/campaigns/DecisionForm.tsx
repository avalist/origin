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
import {
  campaignErrors,
  decisionName,
  isApprovedNow,
  isNewVersion,
  problemText,
  productTitle,
} from './labels'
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

const stopText =
  'แคมเปญจบลงทันทีและเปิดใหม่ไม่ได้ เจ้าของแบรนด์ได้รับอีเมลและเห็นเหตุผล หากต้องการแสดงอีกต้องขอแคมเปญใหม่'

/** What an approval means for the season. */
function seasonNote(season: Campaign['season']) {
  if (!season) return ''
  return [
    season.phase === 'running' ? ' สินค้าจะแสดงในเทศกาลทันที' : '',
    season.areDaysFixed ? '' : ' หลังจากนี้จะเปลี่ยนวันของเทศกาลไม่ได้อีก',
  ].join('')
}

/** Asked before what is final. */
const questions: Partial<Record<string, { title: string; text: string; action: string }>> = {
  refused: {
    title: 'ไม่อนุมัติแคมเปญนี้ใช่ไหม',
    text: 'คำขอนี้จะจบลงและเปิดใหม่ไม่ได้ เจ้าของแบรนด์จะเห็นเหตุผล หากให้แก้แล้วส่งใหม่ได้ เลือกขอให้แก้ไขแทน',
    action: 'ยืนยันไม่อนุมัติ',
  },
  stopped: { title: 'หยุดแคมเปญนี้ใช่ไหม', text: stopText, action: 'ยืนยันหยุดแคมเปญ' },
}

/**
 * Decides one request, or approves an approved campaign again or stops it. An approval counts only for what the operator
 * saw when opening the form.
 */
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
  const isApproved = isApprovedNow(seen)
  const isOver =
    campaign.version !== seen.version ||
    !(isApproved ? isApprovedNow(campaign) : campaign.status === 'submitted')
  // Kept if the new version has gone meanwhile, so that the form can say why it can no longer be approved.
  const canApproveAgain = [...seen.problems, ...campaign.problems].some(isNewVersion)
  const changed = campaign.products.filter(
    ({ id, revisionId }) =>
      revisionId && seen.products.find((product) => product.id === id)?.revisionId !== revisionId,
  )
  const { season } = campaign
  const hasSeasonChanged = season?.version !== seen.season?.version
  const obstacles = isOver
    ? []
    : [
        ...campaign.problems
          .filter((problem) => !isNewVersion(problem))
          .map((problem) => problemText(problem, campaign)),
        ...changed.map(
          (product) =>
            `สินค้า ${productTitle(product)} เปลี่ยนไปหลังจากเปิดแบบฟอร์มนี้ ปิดแบบฟอร์มแล้วดูตัวอย่างอีกครั้งก่อน`,
        ),
        ...(hasSeasonChanged
          ? ['เทศกาลเปลี่ยนไปหลังจากเปิดแบบฟอร์มนี้ ปิดแบบฟอร์มแล้วดูข้อมูลเทศกาลอีกครั้งก่อน']
          : []),
      ]

  const form = useForm<Values>({
    resolver: zodResolver(schemaFor(obstacles.length === 0)),
    // Without a new version, stopping is the only choice.
    defaultValues: { decision: isApproved && !canApproveAgain ? 'stopped' : '', reason: '' },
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
            ...(seen.season && { seasonVersion: seen.season.version }),
          }
        : { version: seen.version, decision, reason: reason ?? null },
    ({ decision }) =>
      onSaved(
        isApproved && decision === 'approved'
          ? 'อนุมัติอีกครั้งแล้ว'
          : `บันทึกผลแล้ว: ${decisionName(decision)}`,
      ),
  )
  const approval = {
    value: 'approved',
    name: isApproved ? 'อนุมัติอีกครั้ง' : decisionName('approved'),
    description: isApproved
      ? 'ใช้กับสินค้าฉบับที่เห็นในหน้านี้เท่านั้น เนื้อหาและช่วงวันเหมือนเดิม'
      : `ใช้กับเนื้อหาและสินค้าฉบับที่เห็นในหน้านี้เท่านั้น${seasonNote(season)}`,
    obstacle: obstacles.length > 0 ? `ยังอนุมัติไม่ได้: ${obstacles.join(' และ')}` : undefined,
  }
  const isOnlyStop = isApproved && !canApproveAgain

  return (
    <ReviewForm
      {...props}
      title={!isApproved ? 'บันทึกผลการตรวจสอบ' : isOnlyStop ? 'หยุดแคมเปญ' : 'อนุมัติอีกครั้งหรือหยุดแคมเปญ'}
      description={isOnlyStop && <p>{stopText}</p>}
      action={isOnlyStop ? 'หยุดแคมเปญ' : 'บันทึกผล'}
      form={form}
      decision={save}
      texts={campaignErrors}
      isOver={isOver}
      overText={isApproved ? 'แคมเปญนี้เปลี่ยนไปหรือจบแล้ว' : 'คำขอนี้เปลี่ยนไปหรือไม่รอผลแล้ว'}
      confirm={(values) => questions[values.decision]}
    >
      {!isOnlyStop && (
        <DecisionChoices
          legend={isApproved ? 'สิ่งที่ต้องการทำ' : undefined}
          choices={
            isApproved
              ? [
                  approval,
                  { value: 'stopped', name: decisionName('stopped'), description: stopText },
                ]
              : [
                  approval,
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
                ]
          }
          error={errors.decision?.message}
          field={form.register('decision')}
        />
      )}
      {decision && decision !== 'approved' && (
        <ReasonField error={errors.reason?.message} field={form.register('reason')} />
      )}
    </ReviewForm>
  )
}
