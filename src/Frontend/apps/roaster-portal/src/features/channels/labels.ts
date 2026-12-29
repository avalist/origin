import type { StatusTone } from '@origin/ui'
import type { Channel } from './queries'

const verificationStates: Record<string, { name: string; tone: StatusTone }> = {
  verified: { name: 'ตรวจแล้ว', tone: 'ok' },
  expired: { name: 'ผลตรวจหมดอายุ', tone: 'stop' },
  withdrawn: { name: 'ผลตรวจถูกยกเลิก', tone: 'stop' },
}

const checkStates: Record<string, { name: string; tone: StatusTone }> = {
  open: { name: 'ได้รหัสแล้ว ยังไม่ได้ขอตรวจ', tone: 'wait' },
  waiting: { name: 'รอผู้ดูแลระบบตรวจ', tone: 'wait' },
  refused: { name: 'ไม่ผ่านการตรวจ', tone: 'stop' },
}

/** A channel can be verified and wait for a new check at once, so it can have two states. */
export function channelStates({ verification, check }: Channel) {
  const states = [
    verification &&
      (verificationStates[verification.status] ?? {
        name: verification.status,
        tone: 'idle' as const,
      }),
    check && (checkStates[check.status] ?? { name: check.status, tone: 'idle' as const }),
  ].filter((state) => !!state)
  return states.length > 0 ? states : [{ name: 'ยังไม่ได้ตรวจ', tone: 'idle' as const }]
}

/** The host that each type must have. The others take any public address. */
export const channelHosts: Record<string, string> = {
  facebook: 'facebook.com',
  instagram: 'instagram.com',
  line: 'line.me',
  tiktok: 'tiktok.com',
  shopee: 'shopee.co.th',
  lazada: 'lazada.co.th',
}

export const channelErrors: Record<string, string> = {
  activity_unavailable: 'ตอนนี้ยังเพิ่ม แก้ไข หรือขอตรวจช่องทางไม่ได้ ข้อมูลเดิมยังอยู่ กรุณาติดต่อผู้ดูแลระบบ',
  channel_limit: 'เพิ่มช่องทางได้ไม่เกิน 10 ช่องทาง นำช่องทางที่ไม่ใช้ออกก่อน',
  channel_unknown: 'ไม่พบช่องทางนี้ อาจถูกนำออกไปแล้ว',
  check_changed: 'สถานะการตรวจเปลี่ยนไปแล้ว ตรวจสอบสถานะล่าสุด แล้วลองอีกครั้ง',
  channel_in_use: 'ที่อยู่นี้ผ่านการตรวจให้แบรนด์อื่นแล้ว',
}
