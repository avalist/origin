import type { StatusTone } from '@origin/ui'
import { formatDate } from '../../shared/time'
import type { Campaign, CampaignFilter, Problem } from './queries'

const types: Record<string, string> = {
  product_launch: 'Product Launch',
  featured_product: 'Featured Product',
  brand_spotlight: 'Brand Spotlight',
}

// A value from a newer API is shown as it is, so that it is never hidden.
export const typeName = (type: string) => types[type] ?? type

export const filterNames: Record<CampaignFilter, string> = {
  submitted: 'รอการตรวจสอบ',
  outdated: 'ต้องอนุมัติอีกครั้ง',
  approved: 'อนุมัติแล้ว',
}

const states: Record<string, [name: string, tone: StatusTone]> = {
  submitted: ['รอการตรวจสอบ', 'wait'],
  returned: ['รอแบรนด์แก้ไข', 'idle'],
  taken_back: ['แบรนด์นำกลับไปแก้', 'idle'],
  upcoming: ['อนุมัติแล้ว', 'ok'],
  running: ['อยู่ในช่วงแคมเปญ', 'ok'],
  ended: ['จบแล้ว', 'idle'],
  refused: ['ไม่อนุมัติ', 'stop'],
  cancelled: ['แบรนด์ยกเลิกแล้ว', 'stop'],
  stopped: ['ผู้ดูแลหยุดแล้ว', 'stop'],
}

/** An approved campaign is told by its days. */
export function campaignState({ status, phase }: { status: string; phase: string | null }) {
  const [name, tone] = states[phase ?? status] ?? [status, 'idle' as const]
  return { name, tone }
}

/** Whether it is approved and still has days left. */
export const isApprovedNow = ({ phase }: Campaign) => phase === 'upcoming' || phase === 'running'

/** A new version of a product hides the campaign, and is the reason to approve it again. */
export const isNewVersion = ({ code }: Problem) => code === 'product_changed'

const decisions: Record<string, string> = {
  approved: 'อนุมัติ',
  returned: 'ขอให้แก้ไข',
  refused: 'ไม่อนุมัติ',
  stopped: 'หยุดแคมเปญ',
}
export const decisionName = (code: string) => decisions[code] ?? code

export const formatDays = (firstDay: string | null, lastDay: string | null) =>
  firstDay && lastDay ? `${formatDate(firstDay)} – ${formatDate(lastDay)}` : 'ยังไม่ได้เลือก'

export const productTitle = ({ title }: { title: string | null }) => title ?? 'ไม่พบชื่อสินค้า'

export const hiddenBrand = 'ลูกค้าไม่เห็นแบรนด์นี้ตอนนี้'

const problems: Record<string, string> = {
  image_not_shown: 'ลูกค้าไม่เห็นภาพของแคมเปญในหน้าร้านแล้ว',
  brand_not_shown: 'ลูกค้าไม่เห็นแบรนด์นี้ตอนนี้ จึงยังดูตัวอย่างไม่ได้',
  first_day_passed: 'ถึงวันเริ่มแล้ว แบรนด์ต้องเลือกวันใหม่',
}

export function problemText(problem: Problem, { products }: Campaign) {
  const { code, productId } = problem
  const product = products.find(({ id }) => id === productId)
  const title = product ? productTitle(product) : ''
  if (isNewVersion(problem)) return `สินค้า ${title} มีฉบับใหม่ที่ยังไม่ได้อนุมัติ`
  if (code === 'product_not_shown') return `ลูกค้าไม่เห็นสินค้า ${title} ตอนนี้`
  return problems[code] ?? code
}

export const campaignErrors: Record<string, string> = {
  activity_unavailable:
    'ตอนนี้อนุมัติไม่ได้ เพราะกิจกรรมแคมเปญไม่ได้เปิดให้แบรนด์นี้ แต่ผลอื่นยังบันทึกได้ ตรวจสอบได้ที่หน้าควบคุมกิจกรรม',
  campaign_unknown: 'ไม่พบแคมเปญนี้',
  campaign_changed: 'คำขอหรือสินค้าเปลี่ยนไปหลังจากที่เปิดดู จึงยังไม่ได้บันทึก หน้านี้แสดงข้อมูลล่าสุดแล้ว',
  campaign_state_invalid:
    'สถานะของแคมเปญเปลี่ยนไปแล้ว อาจมีผู้ดูแลคนอื่นบันทึกก่อน แบรนด์นำกลับไปแก้หรือยกเลิก หรือครบทุกวันแล้ว จึงยังไม่ได้บันทึก',
  campaign_not_showable: 'อนุมัติไม่ได้ เพราะมีสิ่งที่ลูกค้าไม่เห็นตอนนี้ หรือถึงวันเริ่มแล้ว ดูสาเหตุด้านล่าง',
}
