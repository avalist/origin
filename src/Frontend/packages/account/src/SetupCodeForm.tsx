import { zodResolver } from '@hookform/resolvers/zod'
import { Button, Field, Input } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import type { ReactNode } from 'react'
import { useForm } from 'react-hook-form'
import { Link } from 'react-router'
import { z } from 'zod'
import { useAccount } from './account'
import { ErrorAlert } from './ErrorAlert'
import { Page } from './Page'
import { refreshSession } from './session'

const schema = z.object({
  email: z.string().trim().min(1, 'กรุณากรอกอีเมล').max(254, 'อีเมลยาวเกินไป'),
  setupCode: z.string().trim().min(1, 'กรุณากรอกรหัสตั้งค่า').max(64, 'รหัสยาวเกินไป'),
})

export function SetupCodeForm({ intro }: { intro?: ReactNode }) {
  const { api } = useAccount()
  const client = useQueryClient()
  const { register, handleSubmit, formState } = useForm({
    resolver: zodResolver(schema),
    defaultValues: { email: '', setupCode: '' },
  })
  const start = useMutation({
    mutationFn: (body: z.infer<typeof schema>) => api.startSetup(body),
    onSuccess: () => refreshSession(client),
  })
  const { errors } = formState

  return (
    <Page title="ตั้งค่าบัญชี">
      {intro}
      <p>ใช้รหัสตั้งค่าที่ได้รับจากผู้ดูแลเซิร์ฟเวอร์ รหัสมีอายุ 30 นาที</p>
      <ErrorAlert error={start.error} />
      <form
        noValidate
        className="space-y-4"
        onSubmit={(event) => void handleSubmit((values) => start.mutate(values))(event)}
      >
        <Field label="อีเมล" error={errors.email?.message}>
          {(control) => (
            <Input {...control} {...register('email')} type="email" autoComplete="username" />
          )}
        </Field>
        <Field label="รหัสตั้งค่า" error={errors.setupCode?.message}>
          {(control) => (
            <Input
              {...control}
              {...register('setupCode')}
              autoComplete="off"
              autoCapitalize="off"
              spellCheck={false}
            />
          )}
        </Field>
        <Button type="submit" loading={start.isPending}>
          ถัดไป
        </Button>
      </form>
      <p>
        <Link to="/" className="underline">
          กลับไปหน้าเข้าสู่ระบบ
        </Link>
      </p>
    </Page>
  )
}
