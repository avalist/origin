/** What the pages about signing in, the account and saving say for each code in `?problem=`. */
const messages = {
  email_invalid: 'ตรวจสอบอีเมลอีกครั้ง ตัวอย่างที่ใช้ได้คือ name@example.com',
  email_taken: 'อีเมลนี้มีบัญชีอยู่แล้ว',
  code_invalid: 'รหัสไม่ถูกต้องหรือใช้ไม่ได้แล้ว ดูรหัสในอีเมลฉบับล่าสุด หรือขอรหัสใหม่',
  code_limit: 'ขอรหัสของอีเมลนี้ครบจำนวนแล้ว ลองใหม่ภายหลัง หรือใช้วิธีอื่น',
  email_codes_off: 'ตอนนี้ใช้รหัสทางอีเมลไม่ได้ ใช้วิธีอื่นแทน',
  rate_limited: 'ลองถี่เกินไป รอหนึ่งนาทีแล้วลองอีกครั้ง',
  provider_cancelled: 'คุณยกเลิกก่อนเข้าสู่ระบบเสร็จ ลองอีกครั้งหรือใช้วิธีอื่นได้',
  provider_failed: 'เข้าสู่ระบบด้วยผู้ให้บริการนี้ไม่สำเร็จ ลองอีกครั้งหรือใช้วิธีอื่น',
  provider_attempt_ended: 'หมดเวลาแล้ว เลือกผู้ให้บริการอีกครั้ง',
  provider_taken: 'บัญชีของผู้ให้บริการนี้เชื่อมกับบัญชีอื่นอยู่แล้ว',
  provider_already_connected: 'บัญชีของคุณเชื่อมกับผู้ให้บริการนี้ไว้แล้วด้วยบัญชีอื่น',
  provider_unknown: 'ตอนนี้ใช้ผู้ให้บริการนี้ไม่ได้',
  last_way_in: 'นี่เป็นทางเดียวที่เข้าบัญชีนี้ได้ เพิ่มทางอื่นก่อน แล้วจึงเลิกเชื่อม',
  not_confirmed: 'ติ๊กยืนยันก่อนลบบัญชี',
  activity_unavailable: 'ตอนนี้ยังเปิดบัญชีใหม่ เปลี่ยนอีเมล หรือเชื่อมผู้ให้บริการเพิ่มไม่ได้',
  saved_limit: 'บันทึกสินค้าได้ไม่เกิน 500 รายการ และติดตามได้ไม่เกิน 200 ร้าน เอาบางรายการออกก่อน แล้วลองอีกครั้ง',
  saving_paused: 'ตอนนี้ยังบันทึกหรือติดตามเพิ่มไม่ได้ แต่ดูและเอารายการเดิมออกได้',
  sign_in_not_fresh: 'เข้าสู่ระบบอีกครั้งก่อนเปลี่ยนเรื่องนี้ เพื่อยืนยันว่าเป็นคุณ',
  session_ended: 'คุณออกจากระบบแล้ว เข้าสู่ระบบอีกครั้ง',
  failed: 'ระบบมีปัญหา ลองอีกครั้ง',
}

export type ProblemCode = keyof typeof messages

export const isProblemCode = (code: unknown): code is ProblemCode =>
  typeof code === 'string' && Object.hasOwn(messages, code)

/** Nothing for a code that we do not know, because anyone can write one into the address. */
export const problemText = (code: unknown) => (isProblemCode(code) ? messages[code] : undefined)
