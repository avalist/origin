export const categories = ['coffee', 'tea', 'matcha', 'craft_chocolate'] as const

const categoryNames: Record<string, string> = {
  coffee: 'กาแฟ',
  tea: 'ชา',
  matcha: 'มัทฉะ',
  craft_chocolate: 'คราฟต์ช็อกโกแลต',
}

// A value from a newer API is shown as it is, so that it is never hidden.
export const categoryName = (code: string) => categoryNames[code] ?? code

/** The fields of the taxonomy that the server allows in each category. */
const fields: Record<string, readonly string[]> = {
  coffee: ['origin', 'process', 'roast', 'format', 'grind', 'taste', 'tag'],
  tea: ['origin', 'type', 'processing', 'format', 'taste', 'tag'],
  matcha: ['origin', 'intended_use', 'format', 'taste', 'tag'],
  craft_chocolate: ['cacao_origin', 'type', 'format', 'taste', 'tag'],
}

const fieldNames: Record<string, string> = {
  origin: 'แหล่งปลูก',
  process: 'กระบวนการแปรรูป',
  roast: 'ระดับการคั่ว',
  format: 'รูปแบบสินค้า',
  grind: 'ระดับการบด',
  taste: 'กลุ่มรส',
  tag: 'แท็กกลิ่นรส',
  type: 'ประเภท',
  processing: 'วิธีผลิต',
  intended_use: 'การใช้งาน',
  cacao_origin: 'แหล่งปลูกโกโก้',
}

export const fieldsOf = (category: string) => fields[category] ?? []
export const fieldName = (code: string) => fieldNames[code] ?? code
