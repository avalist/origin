import type { StatusTone } from '@origin/ui'
import { formatDay } from '../../shared/labels'
import type { ProductSummary, Revision } from './queries'

/** The server names a field in the terms and in what is missing, and `key` in the attributes of a draft. */
const attributeFields = {
  origin: { key: 'origin', name: 'แหล่งปลูก' },
  process: { key: 'process', name: 'กระบวนการแปรรูป' },
  roast: { key: 'roast', name: 'ระดับการคั่ว' },
  type: { key: 'type', name: 'ประเภท' },
  processing: { key: 'processing', name: 'วิธีผลิต' },
  intended_use: { key: 'intendedUse', name: 'การใช้งาน' },
  cacao_origin: { key: 'cacaoOrigin', name: 'แหล่งปลูกโกโก้' },
} as const

export type AttributeField = keyof typeof attributeFields
export type AttributeKey = (typeof attributeFields)[AttributeField]['key']

const attributes: Record<string, readonly AttributeField[]> = {
  coffee: ['origin', 'process', 'roast'],
  tea: ['origin', 'type', 'processing'],
  matcha: ['origin', 'intended_use'],
  craft_chocolate: ['cacao_origin', 'type'],
}

export const attributesOf = (category: string) =>
  (attributes[category] ?? []).map((field) => ({ field, ...attributeFields[field] }))
export const hasCacaoPercentage = (category: string) => category === 'craft_chocolate'

export type Section = 'details' | 'variants' | 'taste' | 'images'
export const sectionNames: Record<Section, string> = {
  details: 'ข้อมูลสินค้า',
  variants: 'ขนาดและราคา',
  taste: 'รสชาติ',
  images: 'รูปภาพ',
}

const missingItems: Record<string, { name: string; section: Section }> = {
  description: { name: 'รายละเอียด', section: 'details' },
  ...Object.fromEntries(
    Object.entries(attributeFields).map(([field, { name }]) => [
      field,
      { name, section: 'details' as const },
    ]),
  ),
  cacao_percentage: { name: 'เปอร์เซ็นต์โกโก้', section: 'details' },
  variants: { name: 'ขนาดและราคา', section: 'variants' },
  format: { name: 'รูปแบบสินค้า', section: 'variants' },
  grind: { name: 'ระดับการบด', section: 'variants' },
  tastes: { name: 'รสและรสหลัก', section: 'taste' },
  taste: { name: 'รส', section: 'taste' },
  tag: { name: 'แท็กกลิ่นรส', section: 'taste' },
  images: { name: 'รูปภาพ', section: 'images' },
}

/** Something new that the server asks for is still shown, by its code. */
export const missingItem = (code: string) =>
  missingItems[code] ?? { name: code, section: 'details' as const }

export const availabilities = ['available', 'coming_soon', 'sold_out', 'discontinued'] as const

const availabilityStates: Record<string, { name: string; tone: StatusTone }> = {
  available: { name: 'พร้อมขาย', tone: 'ok' },
  coming_soon: { name: 'เร็ว ๆ นี้', tone: 'wait' },
  sold_out: { name: 'หมดชั่วคราว', tone: 'wait' },
  discontinued: { name: 'เลิกขาย', tone: 'stop' },
}

export const availabilityState = (code: string | null): { name: string; tone: StatusTone } =>
  code === null
    ? { name: 'ยังไม่มีสถานะ', tone: 'idle' }
    : (availabilityStates[code] ?? { name: code, tone: 'idle' })

interface ReviewState {
  name: string
  tone: StatusTone
  /** What the brand can do next. */
  next: string
}

const reviewStates: Record<string, ReviewState> = {
  submitted: {
    name: 'รอการตรวจสอบ',
    tone: 'wait',
    next: 'แก้ไขแบบร่างและรูปภาพไม่ได้จนกว่าจะมีผลการตรวจสอบ หากต้องการแก้ไข ให้ดึงกลับก่อน',
  },
  recalled: { name: 'ดึงกลับแล้ว', tone: 'idle', next: 'แก้ไขแบบร่างแล้วส่งฉบับใหม่ได้' },
  correction_required: {
    name: 'ต้องแก้ไข',
    tone: 'stop',
    next: 'อ่านเหตุผล แก้ไขแบบร่าง แล้วส่งฉบับใหม่',
  },
  rejected: {
    name: 'ไม่ผ่านการตรวจสอบ',
    tone: 'stop',
    next: 'อ่านเหตุผล หากแก้ไขได้ ให้แก้แบบร่างแล้วส่งฉบับใหม่',
  },
  approved: {
    name: 'อนุมัติแล้ว',
    tone: 'ok',
    next: 'ผู้บริโภคยังไม่เห็นสินค้านี้ หากข้อมูลเปลี่ยน ให้แก้แบบร่างแล้วส่งฉบับใหม่',
  },
}

/** An approval that no longer counts says more than the decision before it. */
const endedStates: Record<string, ReviewState> = {
  expired: { name: 'ผลอนุมัติหมดอายุ', tone: 'stop', next: 'ส่งฉบับใหม่ให้ตรวจสอบอีกครั้ง' },
  withdrawn: {
    name: 'ผลอนุมัติถูกยกเลิก',
    tone: 'stop',
    next: 'อ่านเหตุผล แก้ไขแบบร่าง แล้วส่งฉบับใหม่',
  },
}

export const reviewState = (
  status: string,
  approval?: Pick<NonNullable<Revision['approval']>, 'state'> | null,
): ReviewState =>
  (approval && endedStates[approval.state]) ??
  reviewStates[status] ?? { name: status, tone: 'idle', next: '' }

/** For the list, which knows the latest version and whether any approval counts. */
export function reviewSummary({
  reviewStatus,
  hasValidApproval,
}: Pick<ProductSummary, 'reviewStatus' | 'hasValidApproval'>): {
  name: string
  tone: StatusTone
  note?: string
} {
  if (reviewStatus === null) return { name: 'ยังไม่ได้ส่ง', tone: 'idle' }
  // The approval that counts can be that of an earlier version, so this does not say that the latest one is approved.
  if (reviewStatus === 'approved')
    return hasValidApproval
      ? { name: 'มีฉบับที่ผลอนุมัติยังใช้ได้', tone: 'ok' }
      : { name: 'ผลอนุมัติสิ้นสุดแล้ว', tone: 'stop' }
  return {
    ...reviewState(reviewStatus),
    note: hasValidApproval ? 'มีฉบับก่อนหน้าที่ผลอนุมัติยังใช้ได้' : undefined,
  }
}

/** The end is the first moment after the last day, so the day is that of the moment before it. */
export const lastDay = (validUntil: string) =>
  formatDay(new Date(Date.parse(validUntil) - 1).toISOString())

export const productErrors: Record<string, string> = {
  product_scope_denied: 'จัดการสินค้าได้เมื่อแบรนด์ผ่านการยืนยันแล้ว และเฉพาะหมวดที่ได้รับอนุมัติ',
  activity_unavailable: 'ตอนนี้ยังจัดการสินค้าไม่ได้ ข้อมูลที่บันทึกแล้วยังอยู่ กรุณาติดต่อผู้ดูแลระบบ',
  product_unknown: 'ไม่พบแบบร่างนี้',
  product_changed: 'แบบร่างในระบบใหม่กว่าที่เปิดอยู่ จึงยังไม่ได้บันทึก สิ่งที่กรอกไว้ยังอยู่',
  listing_waiting: 'มีฉบับที่รอการตรวจสอบอยู่ จึงแก้ไขหรือส่งแบบร่างไม่ได้ หากต้องการแก้ไข ให้ดึงฉบับนั้นกลับก่อน',
  listing_incomplete: 'ยังส่งไม่ได้ เพราะข้อมูลยังไม่ครบ ดูรายการที่ยังขาดด้านล่าง',
  listing_decided: 'ฉบับนี้มีผลการตรวจสอบแล้ว จึงดึงกลับไม่ได้',
  listing_not_waiting: 'ฉบับนี้ถูกดึงกลับไปแล้ว',
  listing_unknown: 'ไม่พบฉบับนี้',
  variant_duplicate: 'มีขนาดที่น้ำหนัก รูปแบบ และระดับการบดซ้ำกัน',
  image_unknown: 'ไม่พบภาพนี้แล้ว',
  image_invalid: 'ไฟล์นี้ใช้ไม่ได้ เลือกภาพ JPEG หรือ PNG ที่เปิดได้ปกติ',
  image_limit: 'แบบร่างหนึ่งมีได้ไม่เกิน 10 ภาพ รวมภาพที่กำลังอัปโหลด',
  rights_required: 'ยืนยันสิทธิ์ใช้ภาพก่อนอัปโหลด',
  payload_too_large: 'ไฟล์นี้ใหญ่เกิน 10 MB',
  files_unavailable: 'ตอนนี้ใช้งานไฟล์ไม่ได้ ลองอีกครั้งภายหลัง',
}

/** What to say beside a field that the server refused. */
export const fieldErrors: Record<string, string> = {
  product_title_required: 'กรอกชื่อสินค้า',
  text_too_long: 'ข้อความยาวเกินไป',
  product_category_invalid: 'เลือกหมวดที่ได้รับอนุมัติ',
  product_term_invalid: 'คำนี้เลือกไม่ได้แล้ว เลือกคำอื่น',
  taste_invalid: 'มีรสที่เลือกไม่ได้แล้ว เลือกใหม่',
  tag_invalid: 'มีแท็กที่เลือกไม่ได้แล้ว เลือกใหม่',
  primary_taste_invalid: 'เลือกรสหลักหนึ่งรสจากรสที่เลือกไว้',
  grams_invalid: 'กรอกจำนวนเต็มมากกว่า 0',
  price_invalid: 'กรอกราคามากกว่า 0 ทศนิยมไม่เกิน 2 ตำแหน่ง',
  availability_invalid: 'เลือกสถานะ',
  variant_terms_invalid: 'รูปแบบหรือระดับการบดนี้เลือกไม่ได้แล้ว เลือกใหม่',
}
