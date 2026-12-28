export const categories = ['coffee', 'tea', 'matcha', 'craft_chocolate'] as const

const categoryNames: Record<string, string> = {
  coffee: 'กาแฟ',
  tea: 'ชา',
  matcha: 'มัทฉะ',
  craft_chocolate: 'คราฟต์ช็อกโกแลต',
}

const ownerStates: Record<string, string> = {
  none: 'ยังไม่มีเจ้าของ',
  invited: 'รอเจ้าของตอบรับ',
  expired: 'คำเชิญหมดอายุ',
  active: 'มีเจ้าของแล้ว',
}

const invitationStatuses: Record<string, string> = {
  pending: 'รอตอบรับ',
  expired: 'หมดอายุแล้ว',
  accepted: 'ตอบรับแล้ว',
  revoked: 'ยกเลิกแล้ว',
}

// None of these says that the email reached anyone.
const emailStatuses: Record<string, string> = {
  waiting: 'รอส่งอีเมล',
  accepted_by_server: 'เซิร์ฟเวอร์อีเมลรับไว้แล้ว',
  retrying: 'กำลังลองส่งอีเมลอีกครั้ง',
  failed: 'ส่งอีเมลไม่สำเร็จ',
  off: 'ระบบอีเมลปิดอยู่ จึงไม่ได้ส่ง',
}

// A value from a newer API is shown as it is, so that it is never hidden.
export const categoryName = (code: string) => categoryNames[code] ?? code
export const ownerStateName = (code: string) => ownerStates[code] ?? code
export const invitationStatusName = (code: string) => invitationStatuses[code] ?? code
export const emailStatusName = (code: string) => emailStatuses[code] ?? code
