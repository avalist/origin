import type { StatusTone } from '@origin/ui'
import { imageErrors } from '../../shared/labels'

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

interface ListingState {
  name: string
  tone: StatusTone
  /** What it means for the brand, and what it can do. */
  next?: string
}

const listingStates: Record<string, ListingState> = {
  published: {
    name: 'เผยแพร่แล้ว',
    tone: 'ok',
    next: 'ใช้ในหน้าร้านของแบรนด์ได้ แต่ยังไม่เปิดให้ผู้บริโภคเห็น ราคาและสถานะขายเปลี่ยนได้ทันทีด้านล่าง หากข้อมูลอื่นเปลี่ยน ให้แก้แบบร่างแล้วเผยแพร่ฉบับใหม่',
  },
  review: {
    name: 'รอการตรวจสอบ',
    tone: 'wait',
    next: 'สินค้านี้ถูกซ่อนจนกว่าจะผ่าน ระหว่างนี้แก้แบบร่างแล้วเผยแพร่ฉบับใหม่ได้ ฉบับใหม่จะเข้าตรวจสอบแทน',
  },
  refused: {
    name: 'ไม่ผ่านการตรวจสอบ',
    tone: 'stop',
    next: 'สินค้านี้ถูกซ่อน อ่านเหตุผล แก้แบบร่าง แล้วเผยแพร่ฉบับใหม่ ฉบับใหม่ต้องผ่านการตรวจสอบก่อน',
  },
  unpublished: {
    name: 'เลิกเผยแพร่แล้ว',
    tone: 'idle',
    next: 'สินค้านี้ถูกซ่อน เผยแพร่อีกครั้งได้เมื่อพร้อม',
  },
  replaced: { name: 'มีฉบับใหม่แทนแล้ว', tone: 'idle' },
}

/** The status of a version, or of a product that was never published. */
export const listingState = (status: string | undefined): ListingState =>
  status === undefined
    ? { name: 'ยังไม่เผยแพร่', tone: 'idle' }
    : (listingStates[status] ?? { name: status, tone: 'idle' })

export const canUnpublish = (status: string | undefined) =>
  status === 'published' || status === 'review' || status === 'refused'

const reviewCauses: Record<string, string> = {
  first_product: 'แบรนด์ยังไม่มีสินค้าที่เคยผ่านการตรวจสอบ',
  open_review: 'ฉบับก่อนหน้าของสินค้านี้ยังไม่ผ่านการตรวจสอบ',
  operator: 'ผู้ดูแลระบบขอตรวจสอบสินค้านี้',
}

/** Why a version went to review. */
export const reviewCause = (code: string) => reviewCauses[code] ?? code

export const productErrors: Record<string, string> = {
  ...imageErrors,
  product_scope_denied: 'จัดการสินค้าได้เมื่อแบรนด์ผ่านการยืนยันแล้วและไม่ถูกระงับ และเฉพาะหมวดที่ได้รับอนุมัติ',
  activity_unavailable: 'ตอนนี้ยังจัดการสินค้าไม่ได้ ข้อมูลที่บันทึกแล้วยังอยู่ กรุณาติดต่อผู้ดูแลระบบ',
  product_unknown: 'ไม่พบแบบร่างนี้',
  product_changed: 'แบบร่างในระบบใหม่กว่าที่เปิดอยู่ จึงยังไม่ได้บันทึก สิ่งที่กรอกไว้ยังอยู่',
  listing_incomplete: 'ยังเผยแพร่ไม่ได้ เพราะข้อมูลยังไม่ครบ ดูรายการที่ยังขาดด้านล่าง',
  listing_unchanged: 'แบบร่างตรงกับฉบับล่าสุดอยู่แล้ว จึงไม่ได้สร้างฉบับใหม่',
  listing_not_published: 'สินค้านี้ไม่ได้เผยแพร่อยู่',
  listing_unknown: 'ไม่พบฉบับนี้',
  variant_duplicate: 'มีขนาดที่น้ำหนัก รูปแบบ และระดับการบดซ้ำกัน',
  image_limit: 'แบบร่างหนึ่งมีได้ไม่เกิน 10 ภาพ รวมภาพที่กำลังอัปโหลด',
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
