import { zodResolver } from '@hookform/resolvers/zod'
import { Alert, Button, Field, Input } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { Link } from 'react-router'
import { z } from 'zod'
import { api } from '../../shared/api'
import { ErrorAlert } from '../../shared/ErrorAlert'
import { Page } from '../../shared/Page'
import { refreshSession } from '../../shared/session'

const schema = z.object({
  email: z.string().trim().min(1, 'กรุณากรอกอีเมล').max(254, 'อีเมลยาวเกินไป'),
  password: z.string().min(1, 'กรุณากรอกรหัสผ่าน').max(128, 'รหัสผ่านยาวเกินไป'),
})

export function SignInForm({ expired }: { expired: boolean }) {
  const client = useQueryClient()
  const { register, handleSubmit, formState } = useForm({
    resolver: zodResolver(schema),
    defaultValues: { email: '', password: '' },
  })
  const signIn = useMutation({
    mutationFn: (body: z.infer<typeof schema>) => api.post('/api/v1/admin/auth/sign-in', { body }),
    onSuccess: () => refreshSession(client),
  })
  const { errors } = formState

  return (
    <Page title="เข้าสู่ระบบ">
      {expired && !signIn.error && <Alert>เซสชันหมดอายุ กรุณาเข้าสู่ระบบอีกครั้ง</Alert>}
      <ErrorAlert error={signIn.error} />
      <form
        noValidate
        className="space-y-4"
        onSubmit={(event) => void handleSubmit((values) => signIn.mutate(values))(event)}
      >
        <Field label="อีเมล" error={errors.email?.message}>
          {(control) => (
            <Input {...control} {...register('email')} type="email" autoComplete="username" />
          )}
        </Field>
        <Field label="รหัสผ่าน" error={errors.password?.message}>
          {(control) => (
            <Input
              {...control}
              {...register('password')}
              type="password"
              autoComplete="current-password"
            />
          )}
        </Field>
        <Button type="submit" loading={signIn.isPending}>
          เข้าสู่ระบบ
        </Button>
      </form>
      <p>
        <Link to="/setup" className="underline">
          ตั้งค่าบัญชีใหม่ด้วยรหัสตั้งค่า
        </Link>
      </p>
    </Page>
  )
}
