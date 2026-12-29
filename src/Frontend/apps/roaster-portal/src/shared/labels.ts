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

const time = new Intl.DateTimeFormat('th-TH', {
  dateStyle: 'medium',
  timeStyle: 'short',
  timeZone: 'Asia/Bangkok',
})

export const formatTime = (value: string) => time.format(new Date(value))
