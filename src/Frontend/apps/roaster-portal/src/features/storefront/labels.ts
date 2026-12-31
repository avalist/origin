import { imageErrors } from '../../shared/labels'
import type { PartType, SectionId, TemplateCode } from './content-values'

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
