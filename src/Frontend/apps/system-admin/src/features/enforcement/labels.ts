import type { Enforcement } from '../../shared/enforcement'

export const targets = ['brand', 'storefront'] as const
export const targetNames: Record<string, string> = {
  brand: 'แบรนด์',
  product: 'สินค้า',
  storefront: 'หน้าร้าน',
  update: 'ข่าวจากร้าน',
}

const restrictionNames: Record<string, string> = {
  brand: 'ระงับแบรนด์',
  product: 'ซ่อนสินค้า',
  storefront: 'ซ่อนหน้าร้าน',
  update: 'ซ่อนข่าว',
}

// A value from a newer API is shown as it is, so that it is never hidden.
export const actionName = ({ kind, target }: Pick<Enforcement, 'kind' | 'target'>) =>
  ({ warning: 'เตือน', termination: 'ยุติแบรนด์', restriction: restrictionNames[target] })[kind] ??
  `${kind} ${target}`

const brandIsHidden =
  'ข้อมูลสาธารณะ สินค้า หน้าร้าน ช่องทาง และภาพทั้งหมดของแบรนด์จะถูกซ่อนทันที แบรนด์ยังแก้ข้อมูลยืนยัน ช่องทาง และทีมงานได้ แต่เปิดหรือแก้สินค้าและหน้าร้านไม่ได้'

const restrictionEffects: Record<string, string> = {
  brand: brandIsHidden,
  product:
    'สินค้านี้และภาพของสินค้าจะถูกซ่อนทันที รวมถึงในหน้าร้าน สินค้าอื่นไม่เปลี่ยน แบรนด์ยังแก้ไขและเผยแพร่ฉบับใหม่ได้ แต่สินค้าจะยังถูกซ่อน',
  storefront:
    'หน้าร้านทั้งหน้าและภาพในหน้าร้านจะถูกซ่อนทันที สินค้าไม่เปลี่ยน แบรนด์ยังแก้ไขและเผยแพร่หน้าร้านใหม่ได้ แต่หน้าร้านจะยังถูกซ่อน',
  update: 'ข่าวนี้จะถูกซ่อนจากผู้ติดตามทันที ข่าวอื่นและสินค้าไม่เปลี่ยน แบรนด์ยังแก้ไขหรือลบข่าวนี้ได้ แต่ข่าวจะยังถูกซ่อน',
}

/** What the action does, by the kinds that this target can have. */
export const effectsOn = (target: string): Record<string, string> => ({
  warning: 'ไม่มีอะไรถูกซ่อน คำเตือนอยู่ในประวัติของแบรนด์และยกเลิกไม่ได้',
  restriction: restrictionEffects[target] ?? '',
  ...(target === 'brand' && { termination: `${brandIsHidden} ใช้เมื่อไม่ให้แบรนด์ขายต่อ` }),
})

export const enforcementErrors: Record<string, string> = {
  enforcement_exists: 'มีมาตรการเดียวกันที่ยังมีผลอยู่แล้ว อาจมีผู้ดูแลคนอื่นบันทึกก่อน จึงไม่ได้บันทึกซ้ำ',
  enforcement_ended: 'มาตรการนี้ถูกยกเลิกไปแล้ว',
  enforcement_unknown: 'ไม่พบมาตรการนี้',
  enforcement_invalid: 'ใช้มาตรการนี้กับสิ่งที่เลือกไม่ได้',
  product_unknown: 'ไม่พบสินค้านี้ในแบรนด์ หรือสินค้าไม่เคยเผยแพร่',
  update_unknown: 'ไม่พบข่าวนี้ แบรนด์อาจลบไปแล้ว',
  reason_invalid: 'เหตุผลใช้ไม่ได้ ใช้ข้อความ 10 ถึง 1,000 ตัวอักษร',
  note_invalid: 'บันทึกหลักฐานใช้ไม่ได้ ใช้ข้อความ 10 ถึง 2,000 ตัวอักษร',
}
