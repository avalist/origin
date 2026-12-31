const tasteNames: Record<string, string> = {
  fresh: 'สดชื่น',
  sweet: 'หอมหวาน',
  smooth: 'นุ่มนวล',
  intense: 'เข้มข้น',
}

const categoryNames: Record<string, string> = {
  coffee: 'กาแฟ',
  tea: 'ชา',
  matcha: 'มัทฉะ',
  craft_chocolate: 'คราฟต์ช็อกโกแลต',
}

const channelTypeNames: Record<string, string> = {
  website: 'เว็บไซต์',
  facebook: 'Facebook',
  instagram: 'Instagram',
  line: 'LINE',
  tiktok: 'TikTok',
  shopee: 'Shopee',
  lazada: 'Lazada',
}

const availabilityNames: Record<string, string> = {
  available: 'พร้อมขาย',
  coming_soon: 'เร็ว ๆ นี้',
  sold_out: 'หมดชั่วคราว',
  discontinued: 'เลิกจำหน่ายแล้ว',
}

/** A code that is not known here is left out, because consumers cannot read codes. */
export const tasteName = (code: string) => tasteNames[code]
export const categoryName = (code: string) => categoryNames[code]
export const availabilityName = (code: string) => availabilityNames[code]
export const channelTypeName = (code: string) => channelTypeNames[code] ?? 'ช่องทางอื่น'

/** Whole baht without decimals, such as ฿320 and ฿1,250.50. */
export function formatPrice(thb: string) {
  const amount = Number(thb)
  const digits = Number.isInteger(amount) ? 0 : 2
  return `฿${amount.toLocaleString('en-US', { minimumFractionDigits: digits, maximumFractionDigits: digits })}`
}
