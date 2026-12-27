import { zodResolver } from '@hookform/resolvers/zod'
import type { components } from '@origin/api-client'
import { Button, Field, Input, Spinner } from '@origin/ui'
import { useMutation, useQuery } from '@tanstack/react-query'
import { QRCodeSVG } from 'qrcode.react'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { api } from '../../shared/api'
import { EndSessionButton } from '../../shared/EndSessionButton'
import { ErrorAlert } from '../../shared/ErrorAlert'
import { Page } from '../../shared/Page'

type Secret = components['schemas']['EnrollmentResponse']
export type Completed = components['schemas']['EnrollmentCompletedResponse']

const code = z
  .string()
  .transform((value) => value.replace(/\s/g, ''))
  .pipe(z.string().regex(/^\d{6}$/, 'กรอกตัวเลข 6 หลัก'))

const withoutPassword = z.object({ code, password: z.string(), confirmation: z.string() })

const withPassword = withoutPassword
  .extend({
    password: z.string().min(12, 'ใช้อย่างน้อย 12 ตัวอักษร').max(128, 'ใช้ไม่เกิน 128 ตัวอักษร'),
  })
  .refine((values) => values.password === values.confirmation, {
    path: ['confirmation'],
    message: 'รหัสผ่านไม่ตรงกัน',
    // Without this the two passwords are compared only when every other field is already valid.
    when: () => true,
  })

/** Adds an authenticator app, and during first setup the password as well. */
export function Enrollment({ onEnrolled }: { onEnrolled: (completed: Completed) => void }) {
  const enrollment = useQuery({
    queryKey: ['enrollment'],
    queryFn: ({ signal }) => api.get('/api/v1/admin/auth/enrollment', { signal }),
    // The secret is not kept after the page is left.
    gcTime: 0,
    staleTime: Infinity,
  })

  return (
    <Page title="ตั้งค่าแอปยืนยันตัวตน">
      {enrollment.data ? (
        <EnrollmentForm enrollment={enrollment.data} onEnrolled={onEnrolled} />
      ) : enrollment.isError ? (
        <>
          <ErrorAlert error={enrollment.error} />
          <Button loading={enrollment.isFetching} onClick={() => void enrollment.refetch()}>
            ลองอีกครั้ง
          </Button>
        </>
      ) : (
        <Spinner>กำลังเตรียมข้อมูล</Spinner>
      )}
      <EndSessionButton>ยกเลิกการตั้งค่า</EndSessionButton>
    </Page>
  )
}

function EnrollmentForm({
  enrollment,
  onEnrolled,
}: {
  enrollment: Secret
  onEnrolled: (completed: Completed) => void
}) {
  const { needsPassword, secret, uri } = enrollment
  const { register, handleSubmit, formState } = useForm({
    resolver: zodResolver(needsPassword ? withPassword : withoutPassword),
    defaultValues: { code: '', password: '', confirmation: '' },
  })
  const complete = useMutation({
    mutationFn: (values: { code: string; password: string }) =>
      api.post('/api/v1/admin/auth/enrollment', {
        body: { code: values.code, password: needsPassword ? values.password : null },
      }),
    onSuccess: onEnrolled,
  })
  const { errors } = formState

  return (
    <>
      <p>สแกนภาพนี้ด้วยแอปยืนยันตัวตน แล้วกรอกรหัส 6 หลักที่แอปแสดง</p>
      {/* Made in the browser. The secret is not sent anywhere. */}
      <QRCodeSVG value={uri} size={208} marginSize={4} title="ภาพ QR สำหรับแอปยืนยันตัวตน" />
      <p>
        หากสแกนไม่ได้ ให้พิมพ์รหัสนี้ในแอป{' '}
        <code className="block font-semibold break-all">{secret.match(/.{1,4}/g)?.join(' ')}</code>
      </p>
      <ErrorAlert
        error={complete.error}
        hint={needsPassword ? 'หากรหัสตั้งค่าหมดอายุแล้ว ให้ขอรหัสใหม่' : undefined}
      />
      <form
        noValidate
        className="space-y-4"
        onSubmit={(event) => void handleSubmit((values) => complete.mutate(values))(event)}
      >
        <Field label="รหัส 6 หลักจากแอป" error={errors.code?.message}>
          {(control) => (
            <Input
              {...control}
              {...register('code')}
              inputMode="numeric"
              autoComplete="one-time-code"
            />
          )}
        </Field>
        {needsPassword && (
          <>
            <Field label="รหัสผ่านใหม่ (อย่างน้อย 12 ตัวอักษร)" error={errors.password?.message}>
              {(control) => (
                <Input
                  {...control}
                  {...register('password')}
                  type="password"
                  autoComplete="new-password"
                />
              )}
            </Field>
            <Field label="ยืนยันรหัสผ่านใหม่" error={errors.confirmation?.message}>
              {(control) => (
                <Input
                  {...control}
                  {...register('confirmation')}
                  type="password"
                  autoComplete="new-password"
                />
              )}
            </Field>
          </>
        )}
        <Button type="submit" loading={complete.isPending}>
          ยืนยัน
        </Button>
      </form>
    </>
  )
}
