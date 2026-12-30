import type { StatusTone } from '@origin/ui'

export { categories, categoryName, fieldName, fieldsOf } from '../../shared/labels'

/** The other fields have a fixed set of terms. */
export const allowsAddition = (field: string) => !['format', 'grind', 'taste'].includes(field)

export const termState = (retired: boolean): { name: string; tone: StatusTone } =>
  retired ? { name: 'เลิกใช้แล้ว', tone: 'stop' } : { name: 'ใช้อยู่', tone: 'ok' }

export const taxonomyErrors: Record<string, string> = {
  taxonomy_code_used: 'รหัสนี้ถูกใช้ในรายการนี้แล้ว ใช้ซ้ำไม่ได้แม้คำเดิมจะเลิกใช้ไปแล้ว',
  taxonomy_field_fixed: 'รายการนี้เพิ่มคำใหม่ไม่ได้',
  taxonomy_term_unknown: 'ไม่พบคำนี้ในระบบ',
  taxonomy_term_changed: 'คำนี้ถูกเปลี่ยนไปแล้ว จึงยังไม่ได้บันทึก สิ่งที่กรอกไว้ยังอยู่',
  recovery_hold: 'ดูหรือแก้ไขคำไม่ได้ในช่วงกู้คืนระบบ ลองอีกครั้งภายหลัง',
}
