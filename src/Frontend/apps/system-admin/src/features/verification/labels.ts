import type { StatusTone } from '@origin/ui'
import { categoryName } from '../../shared/labels'
import type { Channel, Details, ReviewFilter, Submission, Verification } from './queries'

interface State {
  name: string
  tone: StatusTone
}

// A value from a newer API is shown as it is, so that it is never hidden.
const nameIn = (names: Record<string, string>) => (code: string) => names[code] ?? code
const stateIn = (states: Record<string, State>) => (code: string) =>
  states[code] ?? { name: code, tone: 'idle' as const }

export const submissionState = stateIn({
  submitted: { name: 'รอการตรวจสอบ', tone: 'wait' },
  approved: { name: 'อนุมัติแล้ว', tone: 'ok' },
  correction_required: { name: 'ต้องแก้ไข', tone: 'stop' },
  rejected: { name: 'ไม่ผ่านการตรวจสอบ', tone: 'stop' },
})

export const approvalState = stateIn({
  valid: { name: 'ผลอนุมัติใช้ได้', tone: 'ok' },
  expired: { name: 'ผลอนุมัติหมดอายุ', tone: 'stop' },
  withdrawn: { name: 'ผลอนุมัติถูกยกเลิก', tone: 'stop' },
  replaced: { name: 'มีฉบับใหม่แทนแล้ว', tone: 'idle' },
})

const verificationState = stateIn({
  verified: { name: 'ตรวจแล้ว', tone: 'ok' },
  expired: { name: 'ผลตรวจหมดอายุ', tone: 'stop' },
  withdrawn: { name: 'ผลตรวจถูกยกเลิก', tone: 'stop' },
})
const checkState = stateIn({
  open: { name: 'เจ้าของยังไม่ได้ขอตรวจ', tone: 'idle' },
  waiting: { name: 'รอการตรวจสอบ', tone: 'wait' },
  refused: { name: 'ไม่ผ่านการตรวจ', tone: 'stop' },
})

/** A channel can be verified and wait for a new check at once, so it can have two states. */
export function channelStates({ verification, check }: Channel): State[] {
  const states = [
    ...(verification ? [verificationState(verification.status)] : []),
    ...(check ? [checkState(check.status)] : []),
  ]
  return states.length > 0 ? states : [{ name: 'ยังไม่ได้ตรวจ', tone: 'idle' }]
}

/** The approval that counts, or the last one if none does. */
export const lastApproved = ({ approvedNumber, submissions }: Verification) =>
  submissions.find(({ number }) => number === approvedNumber) ??
  submissions.find(({ approval }) => approval && approval.status !== 'replaced')

/** How many submissions and channels wait for an operator. */
export const waitingIn = ({ submissions, channels }: Verification) => ({
  submission: submissions.find(({ status }) => status === 'submitted'),
  channels: channels.filter(({ check }) => check?.status === 'waiting').length,
})

export const filterNames: Record<ReviewFilter, string> = {
  waiting: 'รอการตรวจสอบ',
  agreement_missing: 'ยังไม่ยอมรับข้อตกลงฉบับปัจจุบัน',
  approval_ending: 'ผลอนุมัติสิ้นสุดใน 30 วัน',
}
/** What the time of a review means depends on the filter. */
export const filterTimes: Record<ReviewFilter, string> = {
  waiting: 'รอตั้งแต่',
  agreement_missing: 'เจ้าของเริ่มเมื่อ',
  approval_ending: 'สิ้นสุดเมื่อ',
}
export const reviewKindName = nameIn({
  submission: 'ข้อมูลยืนยันแบรนด์',
  channel: 'ช่องทาง',
  agreement: 'ข้อตกลงผู้ขาย',
  approval: 'ผลอนุมัติ',
})

export const channelTypeName = nameIn({
  website: 'เว็บไซต์',
  facebook: 'Facebook',
  instagram: 'Instagram',
  line: 'LINE',
  tiktok: 'TikTok',
  shopee: 'Shopee',
  lazada: 'Lazada',
  other: 'อื่น ๆ',
})

export const documentName = nameIn({
  identity: 'หลักฐานตัวตน',
  premises: 'หลักฐานที่ตั้ง',
  food_permit: 'ใบอนุญาตด้านอาหาร',
  content_rights: 'สิทธิ์ในเนื้อหา',
})
export const fileTypeName = nameIn({
  'application/pdf': 'PDF',
  'image/jpeg': 'JPEG',
  'image/png': 'PNG',
})

const sellerTypeName = nameIn({ company: 'นิติบุคคล', person: 'บุคคลธรรมดา' })
export const sellerRoleName = nameIn({
  maker: 'ผู้ผลิต',
  importer: 'ผู้นำเข้า',
  reseller: 'ผู้จำหน่ายต่อ',
})

/** Every detail in the order it is shown, under the same names as in the brand portal. */
export const detailNames: Record<keyof Details, string> = {
  sellerType: 'ประเภทผู้ขาย',
  legalName: 'ชื่อตามกฎหมาย',
  registrationNumber: 'เลขทะเบียนนิติบุคคล',
  publicName: 'ชื่อที่ผู้บริโภคเห็น',
  categories: 'หมวดสินค้า',
  roles: 'บทบาทของแบรนด์',
  addressLine: 'ที่อยู่',
  subdistrict: 'ตำบล/แขวง',
  district: 'อำเภอ/เขต',
  province: 'จังหวัด',
  postalCode: 'รหัสไปรษณีย์',
  fullAddressIsPublic: 'การแสดงที่อยู่',
  contactName: 'ชื่อผู้ติดต่อ',
  contactEmail: 'อีเมลผู้ติดต่อ',
  contactPhone: 'โทรศัพท์ผู้ติดต่อ',
  publicEmail: 'อีเมลสาธารณะ',
  publicPhone: 'โทรศัพท์สาธารณะ',
}

/** What one detail says, in words. */
export function detailText(field: keyof Details, details: Details) {
  switch (field) {
    case 'sellerType':
      return details.sellerType && sellerTypeName(details.sellerType)
    case 'categories':
      return details.categories.map(categoryName).join(' · ')
    case 'roles':
      return details.roles.map(sellerRoleName).join(' · ')
    case 'fullAddressIsPublic':
      return details.fullAddressIsPublic ? 'แสดงที่อยู่เต็มต่อสาธารณะ' : 'แสดงเฉพาะอำเภอ/เขตและจังหวัด'
    default:
      return details[field]
  }
}

/** The approved version that a newer one is compared with, or nothing. */
export const comparedWith = (
  { number }: Submission,
  { approvedNumber, submissions }: Verification,
) =>
  approvedNumber !== null && approvedNumber < number
    ? submissions.find((other) => other.number === approvedNumber)
    : undefined

export const reviewErrors: Record<string, string> = {
  activity_unavailable:
    'ตอนนี้บันทึกผลไม่ได้ เพราะกิจกรรมการรับแบรนด์เข้าร่วมไม่ได้เปิดให้แบรนด์นี้ ตรวจสอบได้ที่หน้าควบคุมกิจกรรม',
  agreement_required: 'อนุมัติไม่ได้ เพราะเจ้าของแบรนด์ยังไม่ได้ยอมรับข้อตกลงฉบับปัจจุบัน',
  evidence_expired: 'อนุมัติไม่ได้ เพราะเอกสารที่ต้องใช้หมดอายุหลังจากแบรนด์ส่งข้อมูล',
  submission_decided: 'มีผู้ดูแลคนอื่นบันทึกผลของฉบับนี้ไปแล้ว ผลที่บันทึกก่อนมีผล',
  submission_changed: 'ฉบับนี้ถูกเปลี่ยนไปแล้ว ปิดแบบฟอร์ม ตรวจข้อมูลล่าสุด แล้วบันทึกผลอีกครั้ง',
  submission_unknown: 'ไม่พบฉบับนี้แล้ว',
  not_approved: 'แบรนด์ไม่มีผลอนุมัติที่ใช้ได้อยู่แล้ว',
  channel_unknown: 'ไม่พบช่องทางนี้แล้ว เจ้าของอาจนำออกหรือเปลี่ยนที่อยู่',
  check_changed: 'สถานะการตรวจของช่องทางนี้เปลี่ยนไปแล้ว ตรวจสอบสถานะล่าสุด',
  channel_code_wrong: 'รหัสไม่ตรงกัน ช่องทางนี้ยังรอการตรวจสอบ ตรวจรหัสที่หน้านั้นอีกครั้ง',
  channel_in_use: 'ที่อยู่นี้ผ่านการตรวจให้แบรนด์อื่นอยู่ จึงยืนยันให้แบรนด์นี้ไม่ได้',
  file_unknown: 'ไม่พบไฟล์นี้แล้ว',
  files_unavailable: 'ตอนนี้เปิดไฟล์ไม่ได้ ลองใหม่ภายหลัง',
}
