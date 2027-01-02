import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { api } from '../../shared/api'
import { isActive, type Enforcement } from '../../shared/enforcement'
import { ReasonField, reasonSchema, ReviewForm, type FormProps } from '../../shared/ReviewForm'
import { actionName, enforcementErrors } from './labels'
import { useEnforcement } from './queries'

const schema = z.object({ reason: reasonSchema })

const consequence =
  'ยกเลิกเฉพาะมาตรการนี้ สิ่งที่มาตรการอื่นซ่อนไว้จะยังถูกซ่อน เจ้าของแบรนด์จะเห็นเหตุผลและได้รับอีเมลแจ้ง'

/** Ends one action, so that what it hid can be seen again. */
export function LiftForm({ action, onSaved, ...props }: { action: Enforcement } & FormProps) {
  const { brandId } = props
  const name = [actionName(action), action.productTitle].filter(Boolean).join(' ')
  const form = useForm({ resolver: zodResolver(schema), defaultValues: { reason: '' } })
  const save = useEnforcement(
    brandId,
    (body: { reason: string }) =>
      api.post('/api/v1/admin/brands/{id}/enforcement/{actionId}/lift', {
        path: { id: brandId, actionId: action.id },
        body,
      }),
    () => onSaved(`ยกเลิกมาตรการแล้ว: ${name}`),
  )
  return (
    <ReviewForm
      {...props}
      title={`ยกเลิกมาตรการ: ${name}`}
      description={
        <>
          {action.updateText && (
            <p className="wrap-anywhere whitespace-pre-line">ข่าวตอนบันทึก: {action.updateText}</p>
          )}
          <p>{consequence}</p>
        </>
      }
      action="ยกเลิกมาตรการ"
      form={form}
      decision={save}
      texts={enforcementErrors}
      isOver={!isActive(action)}
      overText="มาตรการนี้ถูกยกเลิกไปแล้ว"
      confirm={() => ({
        title: 'ยกเลิกมาตรการนี้ใช่ไหม',
        text: consequence,
        action: 'ยืนยันยกเลิกมาตรการ',
      })}
    >
      <ReasonField error={form.formState.errors.reason?.message} field={form.register('reason')} />
    </ReviewForm>
  )
}
