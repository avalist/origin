import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { api } from '../../shared/api'
import { ReasonField, reasonSchema, ReviewForm, type FormProps } from '../../shared/ReviewForm'
import { canWithdraw, listingErrors } from './labels'
import { useListingDecision, type Listing, type Revision } from './queries'

const schema = z.object({ reason: reasonSchema })

/** Ends the approval of one version at once. */
export function WithdrawForm({
  listing: { brandId, productId, revisions },
  revision: { id: revisionId, number },
  onSaved,
  ...props
}: { listing: Listing; revision: Revision } & FormProps) {
  const form = useForm({ resolver: zodResolver(schema), defaultValues: { reason: '' } })
  const decision = useListingDecision(
    { brandId, productId },
    (body: z.infer<typeof schema>) =>
      api.post(
        '/api/v1/admin/brands/{brandId}/listings/{productId}/revisions/{revisionId}/withdraw',
        { path: { brandId, productId, revisionId }, body },
      ),
    () => onSaved(`ยกเลิกผลอนุมัติของฉบับที่ ${number} แล้ว`),
  )
  const title = `ยกเลิกผลอนุมัติของฉบับที่ ${number}`
  const consequence = 'ฉบับนี้จะไม่นับว่าอนุมัติทันที แบรนด์จะเห็นเหตุผล และเจ้าของจะได้รับแจ้ง ฉบับอื่นไม่เปลี่ยน'
  return (
    <ReviewForm
      {...props}
      title={title}
      description={<p>{consequence}</p>}
      action="ยกเลิกผลอนุมัติ"
      form={form}
      decision={decision}
      texts={listingErrors}
      isOver={!canWithdraw(revisions.find(({ id }) => id === revisionId)?.approval)}
      confirm={() => ({
        title: `${title}ใช่ไหม`,
        text: consequence,
        action: 'ยืนยันยกเลิกผลอนุมัติ',
      })}
    >
      <ReasonField
        reader="แบรนด์"
        error={form.formState.errors.reason?.message}
        field={form.register('reason')}
      />
    </ReviewForm>
  )
}
