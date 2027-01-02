export const dailyLimit = 3
export const textLength = 500

const approvalRequired = 'เขียนและแก้ข่าวได้เมื่อแบรนด์ผ่านการยืนยันแล้วและไม่ถูกระงับ'

export const addressRequired = 'เจ้าของแบรนด์ต้องเลือกที่อยู่ร้านที่เมนูหน้าร้านก่อน จึงจะเขียนข่าวได้'

export const updateErrors: Record<string, string> = {
  activity_unavailable: 'ตอนนี้ระบบยังไม่เปิดให้เผยแพร่ข่าว แต่ยังลบข่าวเดิมได้ กรุณาติดต่อผู้ดูแลระบบ',
  update_scope_denied: approvalRequired,
  // The list of products says it with this code.
  storefront_scope_denied: approvalRequired,
  shop_address_required: addressRequired,
  update_text_invalid: `ใช้ข้อความ 1 ถึง ${textLength} ตัวอักษร`,
  update_product_invalid: 'สินค้านี้ไม่ได้เผยแพร่อยู่แล้ว เลือกสินค้าอื่นหรือไม่ระบุสินค้า',
  update_limit: `วันนี้เขียนครบ ${dailyLimit} ข่าวแล้ว รวมข่าวที่ลบไป เขียนข่าวใหม่ได้พรุ่งนี้`,
  update_changed:
    'ข่าวนี้ถูกแก้จากที่อื่นหลังจากที่เปิดแบบฟอร์ม จึงยังไม่ได้บันทึก สิ่งที่เขียนไว้ยังอยู่ หากบันทึกอีกครั้ง จะแทนที่ข้อความล่าสุด',
  update_unknown: 'ข่าวนี้ถูกลบไปแล้ว',
}
