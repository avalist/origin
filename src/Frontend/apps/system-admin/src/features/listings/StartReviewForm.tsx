import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { api } from '../../shared/api'
import { ReasonField, reasonSchema, ReviewForm, type FormProps } from '../../shared/ReviewForm'
import { isUnchanged, listingErrors } from './labels'
import { useListingDecision, type Listing, type Revision } from './queries'

const schema = z.object({ reason: reasonSchema })

/** Hides a published version at once, until an operator passes it. */
export function StartReviewForm({
  listing,
  revision,
  onSaved,
  ...props
}: {
  listing: Listing
  /** The version that the operator saw when opening the form. */
  revision: Revision
} & FormProps) {
  const { brandId, productId } = listing
  const { id: revisionId, number, version } = revision
  const form = useForm({ resolver: zodResolver(schema), defaultValues: { reason: '' } })
  const decision = useListingDecision(
    { brandId, productId },
    ({ reason }: z.infer<typeof schema>) =>
      api.post(
        '/api/v1/admin/brands/{brandId}/listings/{productId}/revisions/{revisionId}/review',
        { path: { brandId, productId, revisionId }, body: { version, reason } },
      ),
    () => onSaved(`นำฉบับที่ ${number} เข้าตรวจสอบแล้ว สินค้านี้ถูกซ่อนจนกว่าจะผ่าน`),
  )
  const title = `นำฉบับที่ ${number} เข้าตรวจสอบ`
  const consequence =
    'สินค้านี้จะถูกซ่อนทันทีจนกว่าจะผ่านการตรวจสอบ และไม่มีฉบับก่อนหน้าแสดงแทน แบรนด์จะเห็นเหตุผล และเจ้าของจะได้รับแจ้ง'
  return (
    <ReviewForm
      {...props}
      title={title}
      description={<p>{consequence}</p>}
      action="นำเข้าตรวจสอบ"
      form={form}
      decision={decision}
      texts={listingErrors}
      isOver={!isUnchanged(revision, listing)}
      overText="สินค้านี้เปลี่ยนไปแล้ว"
      confirm={() => ({
        title: `${title}ใช่ไหม`,
        text: consequence,
        action: 'ยืนยันนำเข้าตรวจสอบ',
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
