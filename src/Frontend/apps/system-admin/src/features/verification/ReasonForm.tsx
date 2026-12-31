import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { ReasonField, reasonSchema, ReviewForm, type FormProps } from '../../shared/ReviewForm'
import { reviewErrors } from './labels'
import { useDecision } from './queries'

const schema = z.object({ reason: reasonSchema })

/** Ends, refuses or hides something with a reason, after a question. */
export function ReasonForm({
  brandId,
  title,
  consequence,
  action,
  saved,
  send,
  onSaved,
  ...props
}: {
  title: string
  consequence: string
  action: string
  /** What the page says afterwards. */
  saved: string
  send: (body: { reason: string }) => Promise<unknown>
  isOver: boolean
  /** Says that it is over, as in ReviewForm. */
  overText?: string
} & FormProps) {
  const form = useForm({ resolver: zodResolver(schema), defaultValues: { reason: '' } })
  const decision = useDecision(brandId, send, () => onSaved(saved))
  return (
    <ReviewForm
      {...props}
      title={title}
      description={<p>{consequence}</p>}
      action={action}
      form={form}
      decision={decision}
      texts={reviewErrors}
      confirm={() => ({ title: `${title}ใช่ไหม`, text: consequence, action: `ยืนยัน${action}` })}
    >
      <ReasonField error={form.formState.errors.reason?.message} field={form.register('reason')} />
    </ReviewForm>
  )
}
