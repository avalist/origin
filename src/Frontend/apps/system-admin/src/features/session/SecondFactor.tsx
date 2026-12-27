import { zodResolver } from '@hookform/resolvers/zod'
import { Button, Field, Input } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { api } from '../../shared/api'
import { EndSessionButton } from '../../shared/EndSessionButton'
import { ErrorAlert } from '../../shared/ErrorAlert'
import { Page } from '../../shared/Page'
import { refreshSession } from '../../shared/session'

const methods = {
  authenticator: {
    path: '/api/v1/admin/auth/verify-code',
    title: 'ยืนยันตัวตน',
    label: 'รหัส 6 หลักจากแอปยืนยันตัวตน',
    other: 'ใช้รหัสกู้คืน',
    // Apps and password managers often show the code in two groups.
    schema: z.object({
      code: z
        .string()
        .transform((value) => value.replace(/\s/g, ''))
        .pipe(z.string().regex(/^\d{6}$/, 'กรอกตัวเลข 6 หลัก')),
    }),
  },
  recovery: {
    path: '/api/v1/admin/auth/recovery-code',
    title: 'ใช้รหัสกู้คืน',
    label: 'รหัสกู้คืน',
    other: 'ใช้แอปยืนยันตัวตน',
    schema: z.object({
      code: z.string().trim().min(1, 'กรุณากรอกรหัสกู้คืน').max(64, 'รหัสยาวเกินไป'),
    }),
  },
} as const

type Method = keyof typeof methods

export function SecondFactor() {
  const [method, setMethod] = useState<Method>('authenticator')
  const other = method === 'authenticator' ? 'recovery' : 'authenticator'
  return (
    // The key gives each method an empty form, without the other one's error.
    <CodeForm key={method} method={method} onSwitch={() => setMethod(other)} />
  )
}

function CodeForm({ method, onSwitch }: { method: Method; onSwitch: () => void }) {
  const { path, title, label, other, schema } = methods[method]
  const client = useQueryClient()
  const { register, handleSubmit, formState } = useForm({
    resolver: zodResolver(schema),
    defaultValues: { code: '' },
  })
  const verify = useMutation({
    mutationFn: (body: { code: string }) => api.post(path, { body }),
    onSuccess: () => refreshSession(client),
  })

  return (
    <Page title={title}>
      {method === 'recovery' && <p>รหัสกู้คืนใช้ได้ครั้งเดียว หลังจากใช้แล้วคุณต้องตั้งค่าแอปยืนยันตัวตนใหม่</p>}
      <ErrorAlert error={verify.error} />
      <form
        noValidate
        className="space-y-4"
        onSubmit={(event) => void handleSubmit((values) => verify.mutate(values))(event)}
      >
        <Field label={label} error={formState.errors.code?.message}>
          {(control) => (
            <Input
              {...control}
              {...register('code')}
              inputMode={method === 'authenticator' ? 'numeric' : 'text'}
              autoComplete="one-time-code"
              autoCapitalize="off"
              spellCheck={false}
            />
          )}
        </Field>
        <Button type="submit" loading={verify.isPending}>
          ยืนยัน
        </Button>
      </form>
      <Button variant="quiet" onClick={onSwitch}>
        {other}
      </Button>
      <EndSessionButton>ยกเลิกการเข้าสู่ระบบ</EndSessionButton>
    </Page>
  )
}
