import { ApiConnectionError, ProblemDetailsError } from '@origin/api-client'
import { Alert } from '@origin/ui'

// The server gives the same answer for an unknown account, a wrong secret and a locked account.
const messages: Record<string, string> = {
  sign_in_failed: 'เข้าสู่ระบบไม่ได้ ตรวจสอบข้อมูลที่กรอก หากลองผิดหลายครั้ง ให้รอ 15 นาทีแล้วลองใหม่',
  code_invalid: 'รหัสไม่ถูกต้อง',
  rate_limited: 'มีการลองหลายครั้งเกินไป รอ 1 นาทีแล้วลองอีกครั้ง',
  csrf_invalid: 'โหลดหน้านี้ใหม่แล้วลองอีกครั้ง',
  validation_failed: 'ตรวจสอบข้อมูลที่กรอกแล้วลองอีกครั้ง',
  stage_changed: 'สถานะของกิจกรรมเปลี่ยนไปแล้ว ตรวจสอบสถานะล่าสุดด้านบน แล้วยืนยันอีกครั้งหากยังต้องการ',
  activity_unavailable: 'ยังบันทึกการอนุมัติไม่ได้ เพราะการตั้งค่าสภาพแวดล้อมหรือช่วงการกู้คืนไม่ถูกต้อง',
  permission_denied: 'บัญชีนี้ไม่มีสิทธิ์ทำรายการนี้',
  password_invalid: 'รหัสผ่านต้องมี 12 ถึง 128 ตัวอักษร',
}

function messageFor(error: Error) {
  if (error instanceof ApiConnectionError) return 'ติดต่อระบบไม่ได้ รอสักครู่แล้วลองอีกครั้ง'
  const known = error instanceof ProblemDetailsError ? messages[error.code] : undefined
  return known ?? 'ทำรายการไม่สำเร็จ ลองอีกครั้ง'
}

export function ErrorAlert({ error, hint }: { error: Error | null; hint?: string }) {
  if (!error) return null
  const unexplained = error instanceof ProblemDetailsError && !(error.code in messages)
  return (
    <Alert>
      <p className="font-semibold">{messageFor(error)}</p>
      {hint && <p>{hint}</p>}
      {unexplained && <p className="text-sm text-muted-foreground">รหัสอ้างอิง {error.traceId}</p>}
    </Alert>
  )
}
