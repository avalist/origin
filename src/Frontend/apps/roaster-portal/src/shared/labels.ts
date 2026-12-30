/** The rights an owner can give to staff, in the order the server lists them. */
export const rights = [
  'products.manage',
  'storefront.manage',
  'complaints.reply',
  'reports.read',
  'evidence.access',
] as const

const rightNames: Record<string, string> = {
  'products.manage': 'แก้ร่างสินค้า ราคา สถานะพร้อมขาย และความสดใหม่',
  'storefront.manage': 'แก้หน้าร้านและข่าวของแบรนด์',
  'complaints.reply': 'ตอบเรื่องร้องเรียนของแบรนด์',
  'reports.read': 'ดูยอดรวมของแบรนด์',
  'evidence.access': 'เปิดหลักฐานส่วนตัว (ข้อมูลอ่อนไหว)',
}

/** For tables and headings. The full name says what the right covers. */
const shortRightNames: Record<string, string> = {
  'products.manage': 'สินค้า',
  'storefront.manage': 'หน้าร้านและข่าว',
  'complaints.reply': 'เรื่องร้องเรียน',
  'reports.read': 'ยอดรวม',
  'evidence.access': 'หลักฐานส่วนตัว',
}

export const shortRightName = (right: string) => shortRightNames[right] ?? right

/** Opens private data of other people, so it is marked wherever it is shown. */
export const isSensitiveRight = (right: string) => right === 'evidence.access'

export const rightName = (right: string) => rightNames[right] ?? right

export const roleName = (role: string) => (role === 'owner' ? 'เจ้าของแบรนด์' : 'ทีมงาน')

export const categories = ['coffee', 'tea', 'matcha', 'craft_chocolate'] as const

const categoryNames: Record<string, string> = {
  coffee: 'กาแฟ',
  tea: 'ชา',
  matcha: 'มัทฉะ',
  craft_chocolate: 'คราฟต์ช็อกโกแลต',
}

export const categoryName = (code: string) => categoryNames[code] ?? code

export const channelTypes = [
  'website',
  'facebook',
  'instagram',
  'line',
  'tiktok',
  'shopee',
  'lazada',
  'other',
] as const

const channelTypeNames: Record<string, string> = {
  website: 'เว็บไซต์',
  facebook: 'Facebook',
  instagram: 'Instagram',
  line: 'LINE',
  tiktok: 'TikTok',
  shopee: 'Shopee',
  lazada: 'Lazada',
  other: 'อื่น ๆ',
}

export const channelTypeName = (code: string) => channelTypeNames[code] ?? code

const time = new Intl.DateTimeFormat('th-TH', {
  dateStyle: 'medium',
  timeStyle: 'short',
  timeZone: 'Asia/Bangkok',
})

export const formatTime = (value: string) => time.format(new Date(value))

const day = new Intl.DateTimeFormat('th-TH', { dateStyle: 'medium', timeZone: 'Asia/Bangkok' })

/** For a moment, or for a date without a time. */
export const formatDay = (value: string) => day.format(new Date(value))

const isoDay = new Intl.DateTimeFormat('en-CA', { timeZone: 'Asia/Bangkok' })

/** The date in Thailand, as the API writes dates. */
export const today = () => isoDay.format(new Date())

/** What can go wrong with any image that a brand uploads. */
export const imageErrors = {
  image_unknown: 'ไม่พบภาพนี้แล้ว',
  image_invalid: 'ไฟล์นี้ใช้ไม่ได้ เลือกภาพ JPEG หรือ PNG ที่เปิดได้ปกติ',
  rights_required: 'ยืนยันสิทธิ์ใช้ภาพก่อนอัปโหลด',
  payload_too_large: 'ไฟล์นี้ใหญ่เกิน 10 MB',
  files_unavailable: 'ตอนนี้ใช้งานไฟล์ไม่ได้ ลองอีกครั้งภายหลัง',
}
