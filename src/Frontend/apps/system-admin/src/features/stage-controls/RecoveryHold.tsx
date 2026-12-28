import { Alert } from '@origin/ui'

const holds: Record<string, string> = {
  on: 'ระบบอยู่ระหว่างการกู้คืน ทุกกิจกรรมถูกระงับ การอนุมัติที่บันทึกตอนนี้จะมีผลเมื่อการกู้คืนสิ้นสุด',
  except_case_access:
    'ระบบอยู่ระหว่างการกู้คืน ใช้ได้เฉพาะช่องทางร้องเรียนและช่องทางอุทธรณ์ที่อนุมัติแล้ว กิจกรรมอื่นถูกระงับ',
}
const unknownHold = 'การตั้งค่าการกู้คืนไม่ถูกต้อง ทุกกิจกรรมจึงถูกระงับ แจ้งผู้ดูแลเซิร์ฟเวอร์'

/** A hold stands above every status, so it is shown wherever a status is. */
export const RecoveryHold = ({ hold }: { hold: string }) =>
  hold !== 'off' && (
    <Alert>
      <p className="font-semibold">{holds[hold] ?? unknownHold}</p>
    </Alert>
  )
