import type { StatusTone } from '@origin/ui'
import { fieldName, fieldsOf } from '../../shared/labels'
import { formatDay } from '../../shared/time'
import type { Approval, Listing, ListingFilter, Revision } from './queries'

interface State {
  name: string
  tone: StatusTone
}

// A value from a newer API is shown as it is, so that it is never hidden.
const stateIn = (states: Record<string, State>) => (code: string) =>
  states[code] ?? { name: code, tone: 'idle' as const }

export const revisionState = stateIn({
  submitted: { name: 'รอการตรวจสอบ', tone: 'wait' },
  recalled: { name: 'แบรนด์ดึงกลับ', tone: 'idle' },
  approved: { name: 'อนุมัติแล้ว', tone: 'ok' },
  correction_required: { name: 'ต้องแก้ไข', tone: 'stop' },
  rejected: { name: 'ไม่ผ่านการตรวจสอบ', tone: 'stop' },
})

export const approvalState = stateIn({
  valid: { name: 'ผลอนุมัติใช้ได้', tone: 'ok' },
  expired: { name: 'ผลอนุมัติหมดอายุ', tone: 'stop' },
  withdrawn: { name: 'ผลอนุมัติถูกยกเลิก', tone: 'stop' },
  brand_not_eligible: { name: 'ยังไม่นับ', tone: 'stop' },
})

export const availabilityState = stateIn({
  available: { name: 'พร้อมขาย', tone: 'ok' },
  coming_soon: { name: 'เร็ว ๆ นี้', tone: 'wait' },
  sold_out: { name: 'หมดชั่วคราว', tone: 'wait' },
  discontinued: { name: 'เลิกขาย', tone: 'stop' },
})

export const filterNames: Record<ListingFilter, string> = {
  waiting: 'รอการตรวจสอบ',
  ending: 'ผลอนุมัติสิ้นสุดใน 30 วัน',
}
/** What the time of a row means depends on the filter. */
export const filterTimes: Record<ListingFilter, string> = {
  waiting: 'รอตั้งแต่',
  ending: 'วันสุดท้ายที่ใช้ได้',
}

/** The end is the first moment after the last day, so the day is that of the moment before it. */
export const lastDay = (validUntil: string) =>
  formatDay(new Date(Date.parse(validUntil) - 1).toISOString())

/** The fields that describe the product itself. The others belong to its sizes and tastes. */
export const attributesOf = (category: string) =>
  fieldsOf(category)
    .filter((field) => !['format', 'grind', 'taste', 'tag'].includes(field))
    .map((field) => ({ field, name: fieldName(field) }))

/** Also while the brand is not approved, because the approval would count again once it is. */
export const canWithdraw = (approval: Approval | null | undefined) =>
  approval?.state === 'valid' || approval?.state === 'brand_not_eligible'

export const countingIn = ({ revisions }: Listing) =>
  revisions.filter(({ approval }) => approval?.state === 'valid')

/** The last version that was approved before this one, also if that approval has ended since. */
export const comparedWith = ({ number }: Revision, { revisions }: Listing) =>
  revisions.find((other) => other.number < number && other.approval)

export const listingErrors: Record<string, string> = {
  activity_unavailable:
    'ตอนนี้บันทึกผลไม่ได้ เพราะกิจกรรมการรับแบรนด์เข้าร่วมไม่ได้เปิดให้แบรนด์นี้ ตรวจสอบได้ที่หน้าควบคุมกิจกรรม',
  listing_unknown: 'ไม่พบสินค้าหรือฉบับนี้',
  listing_decided: 'มีผู้ดูแลคนอื่นบันทึกผลของฉบับนี้ไปแล้ว ผลที่บันทึกก่อนมีผล',
  listing_not_waiting: 'แบรนด์ดึงฉบับนี้กลับไปแล้ว จึงบันทึกผลไม่ได้',
  listing_changed: 'ฉบับนี้ถูกเปลี่ยนไปแล้ว ปิดแบบฟอร์ม ตรวจข้อมูลล่าสุด แล้วบันทึกผลอีกครั้ง',
  listing_brand_not_eligible: 'อนุมัติไม่ได้ เพราะแบรนด์ไม่มีผลอนุมัติสำหรับหมวดนี้ในตอนนี้',
  listing_term_retired: 'อนุมัติไม่ได้ เพราะมีคำที่เลิกใช้หลังจากแบรนด์ส่งฉบับนี้ ให้แบรนด์แก้ไขแทน',
  listing_not_approved: 'ฉบับนี้ไม่มีผลอนุมัติที่ใช้ได้อยู่แล้ว',
}
