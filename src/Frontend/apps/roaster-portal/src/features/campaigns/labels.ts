import type { StatusTone } from '@origin/ui'
import { formatDay } from '../../shared/labels'
import type { Campaign, Problem, Season } from './queries'

const types: Record<string, { name: string; description: string }> = {
  product_launch: {
    name: 'Product Launch',
    description: 'สินค้าใหม่ 1 รายการ บนเวทีเปิดตัวของหน้าแรก',
  },
  featured_product: {
    name: 'Featured Product',
    description: 'สินค้า 1 รายการ แสดงเมื่อลูกค้าเลือกรสเดียวกับสินค้า',
  },
  brand_spotlight: {
    name: 'Brand Spotlight',
    description: 'ภาพและเรื่องสั้นของแบรนด์ พร้อมสินค้า 1–2 รายการ',
  },
  seasonal_collection: {
    name: 'Seasonal Collection',
    description: 'สินค้า 1 รายการ แสดงรวมกับแบรนด์อื่นในเทศกาลที่ผู้ดูแลระบบจัด',
  },
}

export const typeName = (type: string) => types[type]?.name ?? type
export const typeDescription = (type: string) => types[type]?.description ?? ''

interface CampaignState {
  name: string
  tone: StatusTone
  /** What it means, and what the owner can do. */
  next: string
}

const states: Record<string, CampaignState> = {
  draft: { name: 'แบบร่าง', tone: 'idle', next: 'ยังไม่ได้ส่งให้ตรวจสอบ' },
  submitted: {
    name: 'รอตรวจสอบ',
    tone: 'wait',
    next: 'ผู้ดูแลระบบกำลังตรวจสอบ หากต้องการแก้ไข ให้นำกลับมาแก้ก่อน',
  },
  returned: {
    name: 'ต้องแก้ไข',
    tone: 'wait',
    next: 'ผู้ดูแลระบบขอให้แก้ไข แก้ตามเหตุผลแล้วส่งอีกครั้ง',
  },
  taken_back: {
    name: 'นำกลับมาแก้',
    tone: 'idle',
    next: 'แคมเปญนี้ไม่ได้รอตรวจสอบแล้ว แก้เสร็จแล้วส่งอีกครั้ง',
  },
  upcoming: {
    name: 'อนุมัติแล้ว',
    tone: 'ok',
    next: 'ยังไม่ถึงวันเริ่ม หากต้องการแก้ไข ให้นำกลับมาแก้ก่อนวันเริ่ม',
  },
  running: {
    name: 'อยู่ในช่วงแคมเปญ',
    tone: 'ok',
    next: 'เริ่มแล้ว จึงแก้ไขไม่ได้ แต่ยังยกเลิกได้',
  },
  ended: { name: 'จบแล้ว', tone: 'idle', next: 'ครบทุกวันของแคมเปญแล้ว' },
  refused: {
    name: 'ไม่อนุมัติ',
    tone: 'stop',
    next: 'แคมเปญนี้แก้หรือส่งอีกไม่ได้ หากต้องการ ให้ขอแคมเปญใหม่',
  },
  cancelled: {
    name: 'ยกเลิกแล้ว',
    tone: 'stop',
    next: 'แคมเปญนี้แก้หรือส่งอีกไม่ได้ หากต้องการ ให้ขอแคมเปญใหม่',
  },
  stopped: {
    name: 'ผู้ดูแลหยุดแล้ว',
    tone: 'stop',
    next: 'แคมเปญนี้จบแล้วและเปิดอีกไม่ได้ หากต้องการ ให้ขอแคมเปญใหม่',
  },
}

/** An approved campaign is told by its days. */
export const campaignState = ({ status, phase }: { status: string; phase: string | null }) =>
  states[phase ?? status] ?? { name: status, tone: 'idle' as const, next: '' }

const decisions: Record<string, string> = {
  approved: 'อนุมัติ',
  returned: 'ขอให้แก้ไข',
  refused: 'ไม่อนุมัติ',
  stopped: 'หยุดแคมเปญ',
}
export const decisionName = (code: string) => decisions[code] ?? code

const problems: Record<string, string> = {
  image_not_shown: 'ลูกค้าไม่เห็นภาพของแคมเปญในหน้าร้านแล้ว',
  brand_not_shown: 'ลูกค้าไม่เห็นแบรนด์ของคุณตอนนี้',
  season_full: 'ตอนนี้เทศกาลนี้เต็มแล้ว คำขอยังรออยู่ และอนุมัติได้เมื่อมีที่ว่าง',
  season_over: 'เทศกาลนี้จบแล้ว จึงอนุมัติคำขอนี้ไม่ได้ ยกเลิกคำขอได้',
}

/** Why visitors cannot see an approved campaign, or why a request for a season cannot be approved now. */
export function problemText({ code, productId }: Problem, { products }: Campaign) {
  const title = products.find(({ id }) => id === productId)?.title ?? ''
  if (code === 'product_changed')
    return `สินค้า ${title} มีฉบับใหม่ ผู้ดูแลระบบทราบแล้วและต้องอนุมัติอีกครั้ง คุณไม่ต้องทำอะไร`
  if (code === 'product_not_shown') return `ลูกค้าไม่เห็นสินค้า ${title} ตอนนี้`
  return problems[code] ?? code
}

export const formatDays = (firstDay: string | null, lastDay: string | null) => {
  if (!firstDay) return 'ยังไม่ได้เลือก'
  return lastDay ? `${formatDay(firstDay)} – ${formatDay(lastDay)}` : `เริ่ม ${formatDay(firstDay)}`
}

/** How many products of a season are approved. */
export const placesText = ({ approvedCount, productLimit }: Season) =>
  `อนุมัติแล้ว ${approvedCount} จาก ${productLimit} สินค้า`

export const isFull = ({ approvedCount, productLimit }: Season) => approvedCount >= productLimit

/** What joining a season means, in place of taking turns. */
export const seasonText =
  'สินค้าที่อนุมัติทุกรายการแสดงพร้อมกัน เรียงลำดับใหม่ทุกครั้งที่เปิดหน้าแรก สินค้าที่อนุมัติหลังเทศกาลเริ่มจะแสดงทันทีจนถึงวันสุดท้าย'

export const closedText = 'ตอนนี้แคมเปญยังไม่เปิด จึงบันทึกและส่งคำขอไม่ได้ แต่ยังดู นำกลับมา ยกเลิก และลบแบบร่างได้'

export const campaignErrors: Record<string, string> = {
  activity_unavailable: closedText,
  campaign_unknown: 'ไม่พบแคมเปญนี้ อาจถูกลบไปแล้ว',
  campaign_changed: 'แคมเปญนี้เปลี่ยนไปแล้ว ตรวจสอบข้อมูลล่าสุดก่อนทำรายการอีกครั้ง',
  campaign_state_invalid: 'สถานะของแคมเปญเปลี่ยนไปแล้ว จึงทำรายการนี้ไม่ได้',
  campaign_limit:
    'ส่งไม่ได้ แบรนด์มีแคมเปญที่รอตรวจสอบหรืออนุมัติแล้วครบจำนวน รอให้จบ หรือนำกลับมาหรือยกเลิกรายการอื่นก่อน สิ่งที่บันทึกไว้ยังอยู่',
  campaign_not_showable: 'ลูกค้ายังไม่เห็นสินค้า ภาพ หรือแบรนด์ในแคมเปญนี้ จึงบันทึกหรือส่งไม่ได้',
  campaign_incomplete: 'กรอกข้อมูลให้ครบก่อนส่ง',
  campaign_season_taken: 'แบรนด์มีคำขอสำหรับเทศกาลนี้แล้ว เปิดคำขอเดิมได้จากช่องเทศกาล',
  season_closed: 'เทศกาลนี้ไม่รับคำขอใหม่แล้ว หรือจบไปแล้ว จึงบันทึกคำขอใหม่หรือส่งไม่ได้',
  campaign_draft_limit: 'มีแบบร่างครบ 10 รายการแล้ว ลบแบบร่างที่ไม่ใช้ก่อน',
}

/** What is wrong with a field, where only the server can tell. */
export const fieldErrors: Record<string, string> = {
  campaign_type_invalid: 'เลือกประเภทอีกครั้ง',
  campaign_season_invalid: 'เลือกเทศกาลที่เปิดรับคำขอ',
  campaign_products_invalid: 'เลือกสินค้าที่ลูกค้าเห็นได้ตอนนี้',
  campaign_image_invalid: 'เลือกภาพที่แสดงอยู่ในหน้าร้านที่เผยแพร่แล้ว',
  campaign_text_invalid: 'ใช้ข้อความย่อหน้าเดียว 20 ถึง 200 ตัวอักษร',
  campaign_days_invalid: 'วันนี้เลือกไม่ได้แล้ว เลือกวันเริ่มใหม่',
  campaign_period_invalid: 'เลือกระยะเวลา',
}
