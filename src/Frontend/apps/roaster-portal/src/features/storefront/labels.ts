import type { StatusTone } from '@origin/ui'
import { imageErrors } from '../../shared/labels'
import type { PartType, SectionId, TemplateCode } from './content-values'
import type { StorefrontDraft } from './queries'

export const templateTexts: Record<TemplateCode, { name: string; about: string }> = {
  products: {
    name: 'เน้นสินค้า',
    about: 'ลูกค้าเห็นสินค้าของร้านก่อน เหมาะกับร้านที่มีสินค้าหลายตัว',
  },
  story: {
    name: 'เน้นเรื่องราว',
    about: 'เล่าที่มาของร้านก่อน แล้วค่อยพาไปดูสินค้า เหมาะกับร้านที่มีเรื่องน่าเล่า',
  },
  gallery: {
    name: 'เน้นภาพ',
    about: 'เปิดด้วยภาพบรรยากาศของร้าน เหมาะกับร้านที่มีภาพสวยหลายภาพ',
  },
}

export const sectionNames: Record<SectionId, string> = {
  hero: 'โลโก้ ภาพ และคำทักทาย',
  colors: 'สีของร้าน',
  products: 'สินค้า',
  story: 'เรื่องของร้าน',
  gallery: 'ภาพบรรยากาศ',
  contact: 'ช่องทางติดต่อ',
  announcement: 'ประกาศ',
}

/** The buttons on the page itself. */
export const partActions: Record<PartType | 'header', string> = {
  header: 'แก้โลโก้และภาพ',
  hero: 'แก้คำทักทาย',
  products: 'เลือกสินค้า',
  story: 'แก้เรื่องของร้าน',
  gallery: 'แก้ภาพ',
  contact: 'เลือกช่องทาง',
  announcement: 'แก้ประกาศ',
}

const paletteNames: Record<string, string> = {
  cream: 'ครีม',
  stone: 'หิน',
  indigo: 'คราม',
  straw: 'ฟาง',
  forest: 'ป่า',
}

export const paletteName = (code: string) => paletteNames[code] ?? code

export const storefrontErrors: Record<string, string> = {
  ...imageErrors,
  storefront_scope_denied: 'จัดการหน้าร้านได้เมื่อแบรนด์ผ่านการยืนยันแล้วและไม่ถูกระงับ และเฉพาะผู้ที่ได้รับสิทธิ์',
  activity_unavailable: 'ตอนนี้ยังจัดการหน้าร้านไม่ได้ สิ่งที่บันทึกไว้แล้วยังอยู่ กรุณาติดต่อผู้ดูแลระบบ',
  storefront_content_invalid: 'หน้าร้านที่เก็บไว้ไม่ตรงกับที่บันทึก จึงเปิดไม่ได้ กรุณาติดต่อผู้ดูแลระบบ',
  storefront_changed: 'มีการบันทึกหน้าร้านจากที่อื่นหลังจากที่เปิดหน้านี้ จึงยังไม่ได้บันทึก สิ่งที่กรอกไว้ยังอยู่',
  image_in_use: 'หน้าร้านที่บันทึกไว้ใช้ภาพนี้อยู่ เอาภาพออกแล้วบันทึกก่อน จึงจะลบได้',
  image_limit: 'เก็บภาพครบจำนวนแล้ว ลบภาพที่ไม่ใช้ใน “ภาพที่เคยใช้” ก่อน',
}

/** Saving can fail after the content was stored, so nothing here says that it was lost. */
export const saveErrors: Record<string, string> = {
  ...storefrontErrors,
  storefront_content_invalid:
    'ตรวจสอบสิ่งที่บันทึกไม่ได้ สิ่งที่กรอกไว้ยังอยู่ ลองอีกครั้ง หากยังไม่ได้ กรุณาติดต่อผู้ดูแลระบบ',
  product_not_available: 'มีสินค้าที่ใช้ไม่ได้แล้ว เอาออกแล้วบันทึกอีกครั้ง',
  channel_not_available: 'มีช่องทางที่ใช้ไม่ได้แล้ว เอาออกแล้วบันทึกอีกครั้ง',
  image_unknown: 'มีภาพที่ถูกลบไปแล้ว เลือกภาพใหม่ตรงช่องที่มีข้อผิดพลาด',
  payload_too_large: 'เนื้อหาหน้าร้านยาวเกินไป ลดข้อความแล้วบันทึกอีกครั้ง',
}

export const textProblems = {
  tooLong: (max: number) => `ยาวเกินไป ใช้ไม่เกิน ${max.toLocaleString('en-US')} ตัวอักษร`,
  markup: 'ใช้ข้อความธรรมดา ไม่มีแท็ก HTML หรืออักขระที่มองไม่เห็น',
}

/** What to say beside a field that the server refused. */
export const fieldErrors: Record<string, string> = {
  palette_unknown: 'เลือกสีจากรายการ',
  text_too_long: 'ข้อความยาวเกินไป',
  text_markup: textProblems.markup,
  image_unknown: 'ภาพนี้ถูกลบไปแล้ว เลือกภาพอื่น',
  product_not_available: saveErrors.product_not_available!,
  channel_not_available: saveErrors.channel_not_available!,
}

/** The newest request says more than an earlier version that is still published. */
export function publicationState({ publicationStatus, acknowledgedVersion }: StorefrontDraft): {
  name: string
  tone: StatusTone
} {
  if (publicationStatus === 'pending') return { name: 'กำลังรอเผยแพร่', tone: 'wait' }
  if (publicationStatus === 'failed') return { name: 'เผยแพร่ไม่สำเร็จ', tone: 'stop' }
  return acknowledgedVersion === null
    ? { name: 'ยังไม่เคยเผยแพร่', tone: 'idle' }
    : { name: 'เผยแพร่แล้ว', tone: 'ok' }
}

/** Why a request failed after it was accepted. */
export const publicationFailures: Record<string, string> = {
  activity_unavailable: 'ตอนนี้ระบบยังไม่เปิดให้เผยแพร่ กรุณาติดต่อผู้ดูแลระบบ',
  storefront_scope_denied: 'เผยแพร่ได้เมื่อแบรนด์ผ่านการยืนยันแล้วและไม่ถูกระงับ',
  storefront_content_invalid: 'ตรวจสอบหน้าร้านที่บันทึกไว้ไม่ได้ ลองเผยแพร่อีกครั้ง หากยังไม่ได้ กรุณาติดต่อผู้ดูแลระบบ',
  not_acknowledged: 'ระบบใช้เวลานานเกินไป ลองเผยแพร่อีกครั้ง',
}

/** Why a request was not accepted. */
export const publishErrors: Record<string, string> = {
  ...storefrontErrors,
  ...publicationFailures,
  shop_address_required: 'เจ้าของแบรนด์ต้องเลือกที่อยู่ร้านก่อน จึงจะเผยแพร่ได้',
  storefront_incomplete: 'มีส่วนที่ข้อมูลยังไม่ครบ ใส่ให้ครบหรือซ่อนส่วนนั้น แล้วบันทึกก่อนเผยแพร่',
  storefront_empty: 'หน้าร้านยังไม่มีส่วนที่แสดง เปิดแสดงอย่างน้อยหนึ่งส่วน แล้วบันทึกก่อนเผยแพร่',
  storefront_reference_invalid: 'มีภาพ สินค้า หรือช่องทางที่ใช้ไม่ได้แล้ว เอาออกหรือเลือกใหม่ แล้วบันทึกก่อนเผยแพร่',
  storefront_changed: 'มีการบันทึกหน้าร้านจากที่อื่น จึงยังไม่ได้เผยแพร่ โหลดข้อมูลล่าสุดแล้วตรวจอีกครั้ง',
}

/** The server decides. This only saves the person from confirming something that it will refuse. */
export const addressRule = /^(?=.{3,40}$)(?=.*[a-z])[a-z0-9]+(-[a-z0-9]+)*$/

export const addressErrors: Record<string, string> = {
  shop_slug_invalid: 'ใช้ a-z ตัวเลข และขีดกลางคั่นได้ทีละตัว 3 ถึง 40 ตัว และมีตัวอักษรอย่างน้อยหนึ่งตัว',
  shop_slug_reserved: 'ระบบใช้ชื่อนี้อยู่ เลือกชื่ออื่น',
  shop_slug_taken: 'มีร้านอื่นใช้ที่อยู่นี้แล้ว เลือกชื่ออื่น',
  shop_slug_fixed: 'แบรนด์นี้เลือกที่อยู่ร้านไปแล้ว และเปลี่ยนไม่ได้',
  not_approved: 'เลือกที่อยู่ร้านได้เมื่อแบรนด์ผ่านการยืนยันแล้ว',
  activity_unavailable: 'ตอนนี้ยังเลือกที่อยู่ร้านไม่ได้ กรุณาติดต่อผู้ดูแลระบบ',
}
