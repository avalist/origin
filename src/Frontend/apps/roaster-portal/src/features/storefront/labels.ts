import { imageErrors } from '../../shared/labels'

export const blockNames: Record<string, string> = {
  hero: 'ข้อความเปิดร้าน',
  story: 'เรื่องราว',
  gallery: 'ภาพ',
  products: 'สินค้า',
  announcement: 'ประกาศ',
  contact: 'ช่องทาง',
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
  storefront_scope_denied: 'จัดการหน้าร้านได้เมื่อแบรนด์ผ่านการยืนยันแล้ว และเฉพาะผู้ที่ได้รับสิทธิ์',
  activity_unavailable: 'ตอนนี้ยังจัดการหน้าร้านไม่ได้ ฉบับร่างที่บันทึกแล้วยังอยู่ กรุณาติดต่อผู้ดูแลระบบ',
  cms_unavailable: 'ตอนนี้เปิดหน้าร้านไม่ได้ ฉบับร่างที่บันทึกแล้วยังอยู่ ลองอีกครั้งภายหลัง',
  cms_content_invalid: 'ฉบับร่างที่เก็บไว้ไม่ตรงกับที่บันทึก จึงเปิดไม่ได้ กรุณาติดต่อผู้ดูแลระบบ',
  storefront_changed: 'ฉบับร่างในระบบใหม่กว่าที่เปิดอยู่ จึงยังไม่ได้บันทึก สิ่งที่กรอกไว้ยังอยู่',
  image_in_use: 'ฉบับร่างที่บันทึกแล้วใช้ภาพนี้อยู่ บันทึกฉบับร่างที่ไม่มีภาพนี้ก่อน จึงจะนำออกได้',
  image_limit: 'คลังภาพเต็มแล้ว รวมภาพที่กำลังอัปโหลด นำภาพที่ไม่ใช้ออกก่อน',
}

/** Saving can fail after the content was stored, so nothing here says that it was lost. */
export const saveErrors: Record<string, string> = {
  ...storefrontErrors,
  cms_unavailable: 'ตอนนี้ยังบันทึกไม่ได้ สิ่งที่กรอกไว้ยังอยู่ ลองบันทึกอีกครั้งภายหลัง',
  cms_content_invalid: 'ตรวจสอบสิ่งที่บันทึกไม่ได้ สิ่งที่กรอกไว้ยังอยู่ ลองอีกครั้ง หากยังไม่ได้ กรุณาติดต่อผู้ดูแลระบบ',
  product_not_available: 'มีสินค้าที่เพิ่มไม่ได้แล้ว ตรวจสอบบล็อกที่มีข้อผิดพลาด',
  channel_not_available: 'มีช่องทางที่เพิ่มไม่ได้แล้ว ตรวจสอบบล็อกที่มีข้อผิดพลาด',
  image_unknown: 'มีภาพที่ไม่อยู่ในคลังแล้ว เลือกภาพใหม่ตรงช่องที่มีข้อผิดพลาด',
  payload_too_large: 'เนื้อหาหน้าร้านยาวเกินไป ลดข้อความแล้วบันทึกอีกครั้ง',
}

export const textProblems = {
  required: 'กรอกข้อความ',
  tooLong: (max: number) => `ใช้ไม่เกิน ${max.toLocaleString('en-US')} ตัวอักษร`,
  markup: 'ใช้ข้อความธรรมดา ไม่มีแท็ก HTML หรืออักขระที่มองไม่เห็น',
}

/** What to say beside a field that the server refused. */
export const fieldErrors: Record<string, string> = {
  palette_unknown: 'เลือกชุดสีจากรายการ',
  text_required: textProblems.required,
  text_too_long: 'ข้อความยาวเกินไป',
  text_markup: textProblems.markup,
  image_unknown: 'ภาพนี้ไม่อยู่ในคลังแล้ว เลือกภาพอื่น',
  product_not_available: 'มีสินค้าที่เพิ่มไม่ได้แล้ว นำออกแล้วบันทึกอีกครั้ง',
  channel_not_available: 'มีช่องทางที่เพิ่มไม่ได้แล้ว นำออกแล้วบันทึกอีกครั้ง',
}
