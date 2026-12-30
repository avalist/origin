import { zodResolver } from '@hookform/resolvers/zod'
import { Field, Input } from '@origin/ui'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { api } from '../../shared/api'
import { ReviewForm, type FormProps } from '../../shared/ReviewForm'
import { reviewErrors } from './labels'
import { useDecision } from './queries'

const schema = z.object({
  code: z.string().trim().min(1, 'กรอกรหัสที่พบ'),
  foundAt: z.string().trim().min(1, 'บอกว่าพบรหัสที่ไหน').max(1000, 'ใช้ไม่เกิน 1,000 ตัวอักษร'),
})

/** The operator enters what the page shows. The right code is never shown here, so it must be found there. */
export function VerifyChannelForm({
  brandId,
  channelId,
  checkId,
  name,
  onSaved,
  ...props
}: { channelId: string; checkId: string; name: string; isOver: boolean } & FormProps) {
  const form = useForm({
    resolver: zodResolver(schema),
    defaultValues: { code: '', foundAt: '' },
  })
  const { errors } = form.formState
  const decision = useDecision(
    brandId,
    (body: z.infer<typeof schema>) =>
      api.post('/api/v1/admin/brands/{id}/channels/{channelId}/checks/{checkId}/verify', {
        path: { id: brandId, channelId, checkId },
        body,
      }),
    () => onSaved(`ตรวจ ${name} แล้ว ใช้ได้ 12 เดือน`),
  )
  return (
    <ReviewForm
      {...props}
      title={`กรอกรหัสของ ${name}`}
      description={<p>เปิดหน้าของช่องทาง หารหัสที่ขึ้นต้นด้วย CC- แล้วกรอกตามที่พบ</p>}
      action="ตรวจรหัส"
      form={form}
      decision={decision}
      texts={reviewErrors}
    >
      <Field label="รหัสที่พบ" error={errors.code?.message}>
        {(control) => (
          <Input
            {...control}
            {...form.register('code')}
            autoComplete="off"
            autoCapitalize="characters"
            spellCheck={false}
            className="sm:w-60"
          />
        )}
      </Field>
      <Field label="พบที่ส่วนใดของหน้า" error={errors.foundAt?.message}>
        {(control) => (
          <Input {...control} {...form.register('foundAt')} placeholder="เช่น คำแนะนำตัวในโปรไฟล์" />
        )}
      </Field>
    </ReviewForm>
  )
}
