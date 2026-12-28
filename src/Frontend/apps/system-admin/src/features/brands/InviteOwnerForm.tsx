import { ErrorAlert } from '@origin/account'
import { zodResolver } from '@hookform/resolvers/zod'
import { Button, Card, Confirm, Field, Input, Textarea } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { api } from '../../shared/api'
import { invitationErrors } from './invitation-errors'
import { brandsKey, type BrandDetail } from './queries'

const email = z.string().trim().min(1, 'กรุณากรอกอีเมล').max(254, 'อีเมลยาวเกินไป')

/** A reason is asked only when the brand has an owner who will lose access. */
const schema = (hasOwner: boolean) =>
  z.object({
    email,
    reason: hasOwner
      ? z.string().trim().min(10, 'ใช้อย่างน้อย 10 ตัวอักษร').max(300, 'ใช้ไม่เกิน 300 ตัวอักษร')
      : z.string(),
  })

type Values = z.infer<ReturnType<typeof schema>>

export function InviteOwnerForm({
  brand,
  onInvited,
}: {
  brand: BrandDetail
  onInvited: (message: string) => void
}) {
  const client = useQueryClient()
  const hasOwner = brand.ownerState === 'active'
  const { register, handleSubmit, reset, formState } = useForm({
    resolver: zodResolver(schema(hasOwner)),
    defaultValues: { email: '', reason: '' },
  })
  // An owner change waits here for a yes.
  const [asked, setAsked] = useState<Values>()
  const invite = useMutation({
    mutationFn: (values: Values) =>
      api.post('/api/v1/admin/brands/{id}/owner-invitations', {
        path: { id: brand.id },
        body: { email: values.email, reason: hasOwner ? values.reason : null },
      }),
    onSuccess: (_, values) => {
      reset()
      onInvited(`บันทึกคำเชิญถึง ${values.email} แล้ว`)
    },
    // Without an answer the invitation may have been saved, so the brand is read again either way.
    onSettled: () => {
      setAsked(undefined)
      return client.invalidateQueries({ queryKey: brandsKey })
    },
  })
  const heading = hasOwner ? 'เปลี่ยนเจ้าของแบรนด์' : 'เชิญเจ้าของแบรนด์'

  return (
    <Card aria-labelledby="invite-heading">
      <form
        noValidate
        className="space-y-4"
        onSubmit={(event) =>
          void handleSubmit((values) => (hasOwner ? setAsked(values) : invite.mutate(values)))(
            event,
          )
        }
      >
        <h2 id="invite-heading">{heading}</h2>
        <ErrorAlert error={invite.error} texts={invitationErrors} />
        <Field label="อีเมลของเจ้าของ" error={formState.errors.email?.message}>
          {(control) => (
            <Input {...control} {...register('email')} type="email" autoComplete="off" />
          )}
        </Field>
        {hasOwner && (
          <Field
            label="เหตุผลที่เปลี่ยนเจ้าของ (10 ถึง 300 ตัวอักษร)"
            error={formState.errors.reason?.message}
          >
            {(control) => <Textarea {...control} {...register('reason')} />}
          </Field>
        )}
        {asked ? (
          <Confirm
            question={`เชิญ ${asked.email} เป็นเจ้าของใหม่ของ ${brand.name} ใช่ไหม เมื่อตอบรับแล้ว ${brand.ownerEmail ?? 'เจ้าของปัจจุบัน'} จะเข้าถึงแบรนด์ไม่ได้ทันที`}
            action="ยืนยันส่งคำเชิญ"
            loading={invite.isPending}
            onConfirm={() => invite.mutate(asked)}
            onCancel={() => setAsked(undefined)}
          />
        ) : (
          <Button type="submit" loading={invite.isPending}>
            ส่งคำเชิญ
          </Button>
        )}
      </form>
    </Card>
  )
}
