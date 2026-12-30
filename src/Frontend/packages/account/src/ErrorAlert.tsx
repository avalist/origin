import { ApiConnectionError, ProblemDetailsError } from '@origin/api-client'
import { Alert } from '@origin/ui'
import { useAccount } from './account'

// The server gives the same answer for an unknown account, a wrong secret and a locked account.
const messages: Record<string, string> = {
  sign_in_failed: 'เข้าสู่ระบบไม่ได้ ตรวจสอบข้อมูลที่กรอก หากลองผิดหลายครั้ง ให้รอ 15 นาทีแล้วลองใหม่',
  code_invalid: 'รหัสไม่ถูกต้อง',
  rate_limited: 'มีการลองหลายครั้งเกินไป รอ 1 นาทีแล้วลองอีกครั้ง',
  csrf_invalid: 'โหลดหน้านี้ใหม่แล้วลองอีกครั้ง',
  validation_failed: 'ตรวจสอบข้อมูลที่กรอกแล้วลองอีกครั้ง',
  permission_denied: 'บัญชีนี้ไม่มีสิทธิ์ทำรายการนี้',
  password_invalid: 'รหัสผ่านต้องมี 12 ถึง 128 ตัวอักษร',
}

/** The server names what is wrong with a field only there. A screen that has words for it can say more. */
const fieldMessage = (error: ProblemDetailsError, texts: Record<string, string> = {}) =>
  Object.values(error.fieldErrors)
    .flat()
    .map(({ code }) => texts[code])
    .find((text) => text)

export function ErrorAlert({
  error,
  hint,
  texts: own,
}: {
  error: Error | null
  hint?: string
  /** Messages by code for this screen, where the portal's general one would mislead. */
  texts?: Record<string, string>
}) {
  const { texts } = useAccount()
  if (!error) return null
  const known =
    error instanceof ProblemDetailsError
      ? (own?.[error.code] ??
        fieldMessage(error, own) ??
        texts.errors?.[error.code] ??
        messages[error.code])
      : undefined
  const message =
    error instanceof ApiConnectionError
      ? 'ติดต่อระบบไม่ได้ รอสักครู่แล้วลองอีกครั้ง'
      : (known ?? 'ทำรายการไม่สำเร็จ ลองอีกครั้ง')
  const unexplained = error instanceof ProblemDetailsError && !known
  return (
    <Alert>
      <p className="font-semibold">{message}</p>
      {hint && <p>{hint}</p>}
      {unexplained && <p className="text-sm text-muted-foreground">รหัสอ้างอิง {error.traceId}</p>}
    </Alert>
  )
}
