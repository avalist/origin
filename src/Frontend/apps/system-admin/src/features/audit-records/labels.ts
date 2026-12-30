import type { StatusTone } from '@origin/ui'

const actions: Record<string, string> = {
  'brand.registered': 'ลงทะเบียนแบรนด์',
  'brand.changed': 'แก้ไขข้อมูลแบรนด์',
  'invitation.issued': 'ออกคำเชิญ',
  'invitation.resent': 'ส่งคำเชิญอีกครั้ง',
  'invitation.revoked': 'ยกเลิกคำเชิญ',
  'invitation.accepted': 'ตอบรับคำเชิญ',
  'membership.started': 'เริ่มเป็นสมาชิกแบรนด์',
  'membership.rights_changed': 'เปลี่ยนสิทธิ์สมาชิก',
  'membership.ended': 'สิ้นสุดการเป็นสมาชิก',
  'agreement.accepted': 'ยอมรับข้อตกลงผู้ขาย',
  'verification.submitted': 'ส่งข้อมูลยืนยันแบรนด์',
  'verification.decided': 'บันทึกผลการตรวจสอบแบรนด์',
  'verification.withdrawn': 'ยกเลิกผลอนุมัติแบรนด์',
  'evidence.opened': 'เปิดเอกสารยืนยันแบรนด์',
  'evidence.removed': 'นำเอกสารยืนยันแบรนด์ออก',
  'channel.added': 'เพิ่มช่องทาง',
  'channel.changed': 'เปลี่ยนที่อยู่ช่องทาง',
  'channel.removed': 'นำช่องทางออก',
  'channel.check_submitted': 'ขอให้ตรวจช่องทาง',
  'channel.verified': 'ตรวจรหัสของช่องทาง',
  'channel.refused': 'ไม่ผ่านการตรวจช่องทาง',
  'channel.withdrawn': 'ยกเลิกผลตรวจช่องทาง',
  'taxonomy_term.created': 'เพิ่มคำที่ใช้กับสินค้า',
  'taxonomy_term.label_corrected': 'แก้ชื่อคำที่ใช้กับสินค้า',
  'taxonomy_term.retired': 'เลิกใช้คำที่ใช้กับสินค้า',
  'taxonomy_term.restored': 'นำคำที่ใช้กับสินค้ากลับมาใช้',
  'product.created': 'สร้างแบบร่างสินค้า',
  'product.edited': 'แก้ไขแบบร่างสินค้า',
  'product.image_attached': 'เพิ่มภาพสินค้า',
  'product.image_removed': 'นำภาพสินค้าออก',
  'listing.submitted': 'ส่งสินค้าให้ตรวจสอบ',
  'listing.recalled': 'ดึงสินค้าที่รอตรวจสอบกลับ',
  'listing.decided': 'บันทึกผลการตรวจสอบสินค้า',
  'listing.withdrawn': 'ยกเลิกผลอนุมัติสินค้า',
  'stage.approved': 'อนุมัติกิจกรรม',
  'stage.paused': 'หยุดกิจกรรมชั่วคราว',
  'stage.reopened': 'เปิดกิจกรรมอีกครั้ง',
  'stage.revoked': 'เพิกถอนการอนุมัติกิจกรรม',
  'work.replayed': 'ส่งงานที่ล้มเหลวทำใหม่',
  'audit.read': 'เปิดดูบันทึกการตรวจสอบ',
  'access.denied': 'ถูกปฏิเสธการเข้าถึง',
  'operator.added': 'เพิ่มผู้ดูแลระบบ',
  'operator.reset': 'รีเซ็ตบัญชีผู้ดูแลระบบ',
  'operator.revoked': 'ปิดบัญชีผู้ดูแลระบบ',
  'operator.signed_in': 'ผู้ดูแลเข้าสู่ระบบ',
  'operator.sign_in_failed': 'ผู้ดูแลเข้าสู่ระบบไม่สำเร็จ',
  'operator.recovery_code_used': 'ผู้ดูแลใช้รหัสกู้คืน',
  'operator.authenticator_enrolled': 'ผู้ดูแลตั้งค่าแอปยืนยันตัวตน',
  'operator.signed_out': 'ผู้ดูแลออกจากระบบ',
  'brand_user.reset': 'รีเซ็ตบัญชีผู้ใช้แบรนด์',
  'brand_user.revoked': 'ปิดบัญชีผู้ใช้แบรนด์',
  'brand_user.signed_in': 'ผู้ใช้แบรนด์เข้าสู่ระบบ',
  'brand_user.sign_in_failed': 'ผู้ใช้แบรนด์เข้าสู่ระบบไม่สำเร็จ',
  'brand_user.recovery_code_used': 'ผู้ใช้แบรนด์ใช้รหัสกู้คืน',
  'brand_user.authenticator_enrolled': 'ผู้ใช้แบรนด์ตั้งค่าแอปยืนยันตัวตน',
  'brand_user.signed_out': 'ผู้ใช้แบรนด์ออกจากระบบ',
}

/** Who acted, what it was done to, and where it belongs. */
const things: Record<string, string> = {
  operator: 'ผู้ดูแลระบบ',
  brand_user: 'ผู้ใช้แบรนด์',
  server_command: 'คำสั่งบนเซิร์ฟเวอร์',
  brand: 'แบรนด์',
  invitation: 'คำเชิญ',
  membership: 'สมาชิกแบรนด์',
  agreement: 'ข้อตกลงผู้ขาย',
  submission: 'ข้อมูลยืนยันแบรนด์',
  evidence_file: 'เอกสารยืนยันแบรนด์',
  approval: 'ผลอนุมัติแบรนด์',
  channel: 'ช่องทาง',
  taxonomy_term: 'คำที่ใช้กับสินค้า',
  product: 'สินค้า',
  listing: 'ฉบับของสินค้าที่ส่งตรวจสอบ',
  activity: 'กิจกรรม',
  outbox_item: 'งานเบื้องหลัง',
  audit_records: 'บันทึกการตรวจสอบ',
  endpoint: 'ปลายทาง API',
  module: 'โมดูล',
}

const outcomes: Record<string, [name: string, tone: StatusTone]> = {
  success: ['สำเร็จ', 'ok'],
  failed: ['ไม่สำเร็จ', 'stop'],
  denied: ['ถูกปฏิเสธ', 'stop'],
}

const fields: Record<string, string> = {
  name: 'ชื่อแบรนด์',
  categories: 'หมวดสินค้า',
  rights: 'สิทธิ์',
  status: 'สถานะ',
}

export const actionCodes = Object.keys(actions)
export const targetTypes = [
  'brand',
  'invitation',
  'membership',
  'agreement',
  'submission',
  'evidence_file',
  'approval',
  'channel',
  'taxonomy_term',
  'product',
  'listing',
  'activity',
  'outbox_item',
  'operator',
  'brand_user',
  'endpoint',
  'audit_records',
]
export const outcomeCodes = Object.keys(outcomes)

// A value from a newer API is shown as it is, so that it is never hidden.
export const actionName = (code: string) => actions[code] ?? code
export const thingName = (code: string) => things[code] ?? code
export const fieldName = (code: string) => fields[code] ?? code
export const outcomeName = (code: string) => outcomes[code]?.[0] ?? code
export const outcomeTone = (code: string) => outcomes[code]?.[1] ?? 'idle'
