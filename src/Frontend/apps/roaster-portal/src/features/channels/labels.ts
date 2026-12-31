import type { StatusTone } from '@origin/ui'

interface ChannelState {
  name: string
  tone: StatusTone
  /** What it means for the brand, and what the owner can do. */
  next?: string
}

const channelStates: Record<string, ChannelState> = {
  live: { name: 'ใช้งานได้', tone: 'ok' },
  review: { name: 'รอการตรวจสอบ', tone: 'wait', next: 'ช่องทางนี้ถูกซ่อนจนกว่าจะผ่าน' },
  refused: {
    name: 'ไม่ผ่านการตรวจสอบ',
    tone: 'stop',
    next: 'ช่องทางนี้ถูกซ่อน หากต้องการให้ตรวจสอบอีกครั้ง ให้เปลี่ยนที่อยู่ หรือนำออกแล้วเพิ่มที่อยู่เดิมใหม่',
  },
}

export const channelState = (status: string): ChannelState =>
  channelStates[status] ?? { name: status, tone: 'idle' }

const reviewCauses: Record<string, string> = {
  open_review: 'ช่องทางหรือที่อยู่นี้เคยเข้าตรวจสอบและยังไม่ผ่าน',
  duplicate_address: 'มีแบรนด์อื่นใช้ที่อยู่นี้ด้วย',
  operator: 'ผู้ดูแลระบบขอตรวจสอบช่องทางนี้',
}

/** Why a channel went to review. */
export const reviewCause = (code: string) => reviewCauses[code] ?? code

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
  activity_unavailable: 'ตอนนี้ยังเพิ่มหรือเปลี่ยนช่องทางไม่ได้ แต่ยังนำออกได้ ข้อมูลเดิมยังอยู่ กรุณาติดต่อผู้ดูแลระบบ',
  channel_limit: 'เพิ่มช่องทางได้ไม่เกิน 10 ช่องทาง นำช่องทางที่ไม่ใช้ออกก่อน',
  channel_unknown: 'ไม่พบช่องทางนี้ อาจถูกนำออกไปแล้ว',
}
