import { ErrorAlert } from '@origin/account'
import { zodResolver } from '@hookform/resolvers/zod'
import { Button, ConfirmDialog, Field, Input, Textarea } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useEffect, useState } from 'react'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { api } from '../../shared/api'
import { invitationErrors } from './invitation-errors'
import { brandsKey, type BrandDetail } from './queries'
import { FormActions } from '../../shared/Section'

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
  onUnsaved,
  onInvited,
  onCancel,
  focusTop,
}: {
  brand: BrandDetail
  onUnsaved: (isUnsaved: boolean) => void
  onInvited: (message: string) => void
  onCancel: () => void
  focusTop: () => void
}) {
  const client = useQueryClient()
  const hasOwner = brand.ownerState === 'active'
  const { register, handleSubmit, setFocus, formState } = useForm({
    resolver: zodResolver(schema(hasOwner)),
    defaultValues: { email: '', reason: '' },
  })
  const { isDirty } = formState
  useEffect(() => setFocus('email'), [setFocus])
  useEffect(() => onUnsaved(isDirty), [onUnsaved, isDirty])
  // An owner change waits here for a yes.
  const [asked, setAsked] = useState<Values>()
  const invite = useMutation({
    mutationFn: (values: Values) =>
      api.post('/api/v1/admin/brands/{id}/owner-invitations', {
        path: { id: brand.id },
        body: { email: values.email, reason: hasOwner ? values.reason : null },
      }),
    // Without an answer the invitation may have been saved, so the brand is read again either way.
    onSettled: () => client.invalidateQueries({ queryKey: brandsKey }),
    onSuccess: (_, values) => onInvited(`บันทึกคำเชิญถึง ${values.email} แล้ว`),
  })
  const error = <ErrorAlert error={invite.error} texts={invitationErrors} />

  return (
    <>
      <form
        noValidate
        aria-label={hasOwner ? 'เปลี่ยนเจ้าของแบรนด์' : 'เชิญเจ้าของแบรนด์'}
        className="border-t"
        onSubmit={(event) =>
          void handleSubmit((values) => (hasOwner ? setAsked(values) : invite.mutate(values)))(
            event,
          )
        }
      >
        <div className="max-w-2xl space-y-4 px-4 py-4">
          {!asked && error}
          <Field
            label={hasOwner ? 'อีเมลของเจ้าของใหม่' : 'อีเมลของเจ้าของ'}
            error={formState.errors.email?.message}
          >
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
        </div>
        <FormActions note={isDirty ? 'ยังไม่ได้ส่งคำเชิญ' : ''}>
          <Button variant="quiet" onClick={onCancel}>
            ยกเลิก
          </Button>
          <Button type="submit" loading={invite.isPending}>
            ส่งคำเชิญ
          </Button>
        </FormActions>
      </form>
      <ConfirmDialog
        open={!!asked}
        title={`เปลี่ยนเจ้าของ ${brand.name} ใช่ไหม`}
        action="ยืนยันส่งคำเชิญ"
        loading={invite.isPending}
        onConfirm={() => asked && invite.mutate(asked)}
        onCancel={() => {
          invite.reset()
          setAsked(undefined)
        }}
        onClosed={focusTop}
      >
        {error}
        <p>
          เมื่อ {asked?.email} ตอบรับ {brand.ownerEmail ?? 'เจ้าของปัจจุบัน'} จะเข้าถึงแบรนด์นี้ไม่ได้ทันที
        </p>
      </ConfirmDialog>
    </>
  )
}
