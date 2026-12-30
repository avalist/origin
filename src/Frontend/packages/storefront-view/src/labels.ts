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

/** A code that is not known here is left out, because consumers cannot read codes. */
export const tasteName = (code: string) => tasteNames[code]
export const categoryName = (code: string) => categoryNames[code]
export const channelTypeName = (code: string) => channelTypeNames[code] ?? 'ช่องทางอื่น'

const day = new Intl.DateTimeFormat('th-TH', { dateStyle: 'medium', timeZone: 'Asia/Bangkok' })

export const formatDay = (value: string) => day.format(new Date(value))
