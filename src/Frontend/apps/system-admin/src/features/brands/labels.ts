import type { StatusTone } from '@origin/ui'

export const categories = ['coffee', 'tea', 'matcha', 'craft_chocolate'] as const

export const ownerStates = ['none', 'invited', 'expired', 'active'] as const

const categoryNames: Record<string, string> = {
  coffee: 'กาแฟ',
  tea: 'ชา',
  matcha: 'มัทฉะ',
  craft_chocolate: 'คราฟต์ช็อกโกแลต',
}

const ownerStateNames: Record<string, string> = {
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

const ownerStateTones: Record<string, StatusTone> = {
  invited: 'wait',
  expired: 'stop',
  active: 'ok',
}

const invitationTones: Record<string, StatusTone> = {
  pending: 'wait',
  expired: 'stop',
  accepted: 'ok',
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
export const ownerStateName = (code: string) => ownerStateNames[code] ?? code
export const invitationStatusName = (code: string) => invitationStatuses[code] ?? code
export const emailStatusName = (code: string) => emailStatuses[code] ?? code
export const ownerStateTone = (code: string) => ownerStateTones[code] ?? 'idle'
export const invitationTone = (code: string) => invitationTones[code] ?? 'idle'
