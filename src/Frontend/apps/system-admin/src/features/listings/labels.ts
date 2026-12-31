import type { StatusTone } from '@origin/ui'
import { fieldName, fieldsOf } from '../../shared/labels'
import type { Listing, ListingFilter, Revision } from './queries'

interface State {
  name: string
  tone: StatusTone
}

// A value from a newer API is shown as it is, so that it is never hidden.
const stateIn = (states: Record<string, State>) => (code: string) =>
  states[code] ?? { name: code, tone: 'idle' as const }

export const revisionState = stateIn({
  published: { name: 'เผยแพร่แล้ว', tone: 'ok' },
  review: { name: 'รอการตรวจสอบ', tone: 'wait' },
  refused: { name: 'ไม่ผ่านการตรวจสอบ', tone: 'stop' },
  unpublished: { name: 'แบรนด์เลิกเผยแพร่', tone: 'idle' },
  replaced: { name: 'มีฉบับใหม่แทนแล้ว', tone: 'idle' },
})

const reviewCauses: Record<string, string> = {
  first_product: 'แบรนด์ยังไม่มีสินค้าที่เคยผ่านการตรวจสอบ',
  open_review: 'ฉบับก่อนหน้ายังไม่ผ่านการตรวจสอบ',
  operator: 'ผู้ดูแลขอตรวจสอบ',
}
/** Why a version went to review. */
export const reviewCauseName = (code: string) => reviewCauses[code] ?? code

export const availabilityState = stateIn({
  available: { name: 'พร้อมขาย', tone: 'ok' },
  coming_soon: { name: 'เร็ว ๆ นี้', tone: 'wait' },
  sold_out: { name: 'หมดชั่วคราว', tone: 'wait' },
  discontinued: { name: 'เลิกขาย', tone: 'stop' },
})

export const filterNames: Record<ListingFilter, string> = {
  review: 'รอการตรวจสอบ',
  published: 'เผยแพร่แล้ว',
}

/** The fields that describe the product itself. The others belong to its sizes and tastes. */
export const attributesOf = (category: string) =>
  fieldsOf(category)
    .filter((field) => !['format', 'grind', 'taste', 'tag'].includes(field))
    .map((field) => ({ field, name: fieldName(field) }))

/** The version that decides for the product: the newest that no later one replaced. */
export const latestOf = ({ revisions }: Listing) =>
  revisions.find(({ status }) => status !== 'replaced') ?? revisions[0]

/** Whether the version that the operator saw still decides, and nobody has acted on it since. */
export const isUnchanged = ({ id, version }: Revision, listing: Listing) => {
  const latest = latestOf(listing)
  return latest?.id === id && latest.version === version
}

/** The last version before this one that ever passed a review. */
export const comparedWith = ({ number }: Revision, { revisions }: Listing) =>
  revisions.find((other) => other.number < number && other.passedAt)

export const listingErrors: Record<string, string> = {
  activity_unavailable:
    'ตอนนี้บันทึกผลไม่ได้ เพราะกิจกรรมการรับแบรนด์เข้าร่วมไม่ได้เปิดให้แบรนด์นี้ ตรวจสอบได้ที่หน้าควบคุมกิจกรรม',
  listing_unknown: 'ไม่พบสินค้าหรือฉบับนี้',
  listing_changed:
    'สินค้านี้เปลี่ยนไปแล้ว อาจมีผู้ดูแลคนอื่นบันทึกก่อน หรือแบรนด์เผยแพร่ฉบับใหม่หรือเลิกเผยแพร่ จึงยังไม่ได้บันทึก',
  listing_not_published: 'ฉบับนี้ไม่ได้เผยแพร่อยู่ จึงนำเข้าตรวจสอบไม่ได้',
  listing_brand_not_eligible: 'ให้ผ่านไม่ได้ เพราะแบรนด์ไม่มีผลอนุมัติสำหรับหมวดนี้ในตอนนี้ หรือถูกระงับอยู่',
  listing_term_retired:
    'ให้ผ่านไม่ได้ เพราะมีคำที่เลิกใช้หลังจากแบรนด์เผยแพร่ฉบับนี้ บันทึกว่าไม่ผ่านเพื่อให้แบรนด์แก้ไขแทน',
}
