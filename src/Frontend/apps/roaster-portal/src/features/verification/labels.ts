import type { StatusTone } from '@origin/ui'
import { today } from '../../shared/labels'
import type { Details, Submission, Verification } from './queries'

export type Part = 'business' | 'premises' | 'documents'

export const partNames: Record<Part, string> = {
  business: 'ธุรกิจ',
  premises: 'ที่ตั้งและการติดต่อ',
  documents: 'เอกสาร',
}

export const sellerTypes = ['company', 'person'] as const
const sellerTypeNames: Record<string, string> = { company: 'นิติบุคคล', person: 'บุคคลธรรมดา' }
export const sellerTypeName = (code: string) => sellerTypeNames[code] ?? code

export const roles = ['maker', 'importer', 'reseller'] as const
const roleNames: Record<string, string> = {
  maker: 'ผู้ผลิต',
  importer: 'ผู้นำเข้า',
  reseller: 'ผู้จำหน่ายต่อ',
}
export const sellerRoleName = (code: string) => roleNames[code] ?? code

/** Every detail, in the order of the forms. The part is where it can be changed. */
export const detailFields: Record<
  keyof Details,
  { name: string; part: 'business' | 'premises'; isOptional?: boolean }
> = {
  sellerType: { name: 'ประเภทผู้ขาย', part: 'business' },
  legalName: { name: 'ชื่อตามกฎหมาย', part: 'business' },
  registrationNumber: { name: 'เลขทะเบียนนิติบุคคล', part: 'business' },
  publicName: { name: 'ชื่อที่ผู้บริโภคเห็น', part: 'business' },
  categories: { name: 'หมวดสินค้า', part: 'business' },
  roles: { name: 'บทบาทของแบรนด์', part: 'business' },
  addressLine: { name: 'ที่อยู่', part: 'premises' },
  subdistrict: { name: 'ตำบล/แขวง', part: 'premises' },
  district: { name: 'อำเภอ/เขต', part: 'premises' },
  province: { name: 'จังหวัด', part: 'premises' },
  postalCode: { name: 'รหัสไปรษณีย์', part: 'premises' },
  fullAddressIsPublic: { name: 'การแสดงที่อยู่', part: 'premises', isOptional: true },
  contactName: { name: 'ชื่อผู้ติดต่อ', part: 'premises' },
  contactEmail: { name: 'อีเมลผู้ติดต่อ', part: 'premises' },
  contactPhone: { name: 'โทรศัพท์ผู้ติดต่อ', part: 'premises' },
  publicEmail: { name: 'อีเมลสาธารณะ', part: 'premises', isOptional: true },
  publicPhone: { name: 'โทรศัพท์สาธารณะ', part: 'premises', isOptional: true },
}

/** How many required details of a part are empty. The server decides when the owner submits. */
export const countMissing = (details: Details, part: Part) =>
  Object.entries(detailFields).filter(([key, field]) => {
    if (field.part !== part || field.isOptional) return false
    if (key === 'registrationNumber' && details.sellerType !== 'company') return false
    const value = details[key as keyof Details]
    return Array.isArray(value) ? value.length === 0 : !value
  }).length

const documentNames: Record<string, string> = {
  identity: 'หลักฐานตัวตน',
  premises: 'หลักฐานที่ตั้ง',
  food_permit: 'ใบอนุญาตด้านอาหาร',
  content_rights: 'สิทธิ์ในเนื้อหา',
}
export const documentName = (type: string) => documentNames[type] ?? type

export const documentHints: Record<string, string> = {
  identity: 'หนังสือรับรองบริษัท หรือบัตรประชาชนของเจ้าของ หากใช้บัตรประชาชน ให้ปิดศาสนาและหมู่เลือดก่อนอัปโหลด',
  premises: 'หลักฐานที่อยู่ หรือสิทธิ์ใช้สถานที่ เช่น สัญญาเช่า',
  food_permit: 'หากไม่ต้องมีใบอนุญาต ให้บอกเหตุผลแทน',
  content_rights: 'ต้องยืนยันสิทธิ์ใช้ชื่อ โลโก้ และภาพ จะแนบไฟล์ด้วยหรือไม่ก็ได้',
}

const problemNames: Record<string, string> = {
  required: 'ยังไม่ได้กรอก',
  document_missing: 'ยังไม่มีไฟล์',
  document_unfinished: 'มีไฟล์ที่อัปโหลดไม่เสร็จ',
  expiry_missing: 'ยังไม่ได้ระบุวันหมดอายุ',
  document_expired: 'เอกสารหมดอายุแล้ว',
  confirmation_required: 'ยังไม่ได้ยืนยันสิทธิ์',
}

type Requirement = Verification['checklist']['items'][number]

/** What one kind of document still needs, or nothing. Mirrors the server, which decides when the owner submits. */
export function documentProblem({ type, rule }: Requirement, submission: Submission) {
  const files = submission.documents.filter((document) => document.type === type)
  const isFileNeeded =
    rule === 'required' || (rule === 'required_or_reason' && !submission.noFoodPermitReason)
  const code =
    rule === 'confirmation' && !submission.contentRightsConfirmed
      ? 'confirmation_required'
      : isFileNeeded && files.length === 0
        ? 'document_missing'
        : files.some(({ state }) => state !== 'stored')
          ? 'document_unfinished'
          : files.some(({ expiresOn, neverExpires }) => !expiresOn && !neverExpires)
            ? 'expiry_missing'
            : rule !== 'confirmation' &&
                files.some(({ expiresOn }) => expiresOn && expiresOn < today())
              ? 'document_expired'
              : undefined
  return code && problemNames[code]
}

/** One part that stops a submission, from a field path such as `documents.identity`. */
export function describeProblem(path: string, code: string) {
  const key = path.slice(path.indexOf('.') + 1)
  const detail = path.startsWith('details.') ? detailFields[key as keyof Details] : undefined
  return {
    part: detail?.part ?? 'documents',
    text: `${detail?.name ?? documentName(key)}: ${problemNames[code] ?? 'ต้องแก้ไข'}`,
  }
}

export const verificationErrors: Record<string, string> = {
  activity_unavailable: 'ตอนนี้ยังยอมรับ บันทึก อัปโหลด หรือส่งข้อมูลไม่ได้ ข้อมูลที่บันทึกแล้วยังอยู่ กรุณาติดต่อผู้ดูแลระบบ',
  agreement_changed: 'ข้อตกลงมีฉบับใหม่ อ่านฉบับล่าสุดแล้วยอมรับอีกครั้ง',
  agreement_placeholder: 'ข้อตกลงนี้เป็นฉบับตัวอย่าง จึงยังยอมรับไม่ได้',
  agreement_required: 'ยอมรับข้อตกลงฉบับปัจจุบันก่อนส่ง',
  submission_waiting: 'ข้อมูลถูกส่งไปแล้ว แก้ไขไม่ได้จนกว่าจะมีผลการตรวจสอบ',
  submission_changed: 'แบบร่างถูกเปลี่ยนไปแล้ว ตรวจสอบข้อมูลล่าสุด แล้วลองอีกครั้ง',
  submission_incomplete: 'ยังส่งไม่ได้ แก้ไขรายการต่อไปนี้ก่อน',
  uploads_disabled: 'ระบบยังไม่เปิดให้อัปโหลดไฟล์',
  file_type_invalid: 'ไฟล์นี้ใช้ไม่ได้ ใช้ไฟล์ PDF, JPEG หรือ PNG ที่สมบูรณ์',
  file_empty: 'ไฟล์นี้ว่างเปล่า เลือกไฟล์อื่น',
  payload_too_large: 'ไฟล์ใหญ่เกิน 10 MB เลือกไฟล์ที่เล็กกว่า',
  files_unavailable: 'ตอนนี้ใช้งานไฟล์ไม่ได้ หากมีไฟล์ที่อัปโหลดไม่เสร็จ ให้นำออกแล้วลองใหม่ภายหลัง',
  file_limit: 'แนบไฟล์ได้ไม่เกิน 20 ไฟล์ นำไฟล์ที่ไม่ใช้ออกก่อน',
  file_unknown: 'ไม่พบไฟล์นี้ อาจถูกนำออกไปแล้ว',
  file_in_use: 'ไฟล์นี้อยู่ในข้อมูลที่ส่งไปแล้ว จึงนำออกไม่ได้',
}

interface State {
  name: string
  tone: StatusTone
  next: string
}

const approvalStates: Record<string, State> = {
  valid: { name: 'อนุมัติแล้ว', tone: 'ok', next: 'หากข้อมูลเปลี่ยน ให้ส่งฉบับใหม่มาตรวจสอบ' },
  expired: {
    name: 'ผลอนุมัติหมดอายุ',
    tone: 'stop',
    next: 'ส่งฉบับใหม่มาตรวจสอบเพื่อให้แบรนด์ผ่านการยืนยันอีกครั้ง',
  },
  withdrawn: {
    name: 'ผลอนุมัติถูกยกเลิก',
    tone: 'stop',
    next: 'อ่านเหตุผล แก้ไข แล้วส่งฉบับใหม่มาตรวจสอบ',
  },
}

export const approvalState = (status: string): State =>
  approvalStates[status] ?? { name: status, tone: 'idle', next: '' }

/** Where the brand stands, and what its owner can do next. */
export function verificationState({ approval, inProgress, latestDecision }: Verification): State {
  if (inProgress) return submissionState(inProgress)
  if (latestDecision?.status === 'correction_required')
    return { name: 'ต้องแก้ไข', tone: 'stop', next: 'อ่านเหตุผล แล้วแก้จากข้อมูลเดิมและส่งใหม่' }
  if (latestDecision?.status === 'rejected')
    return {
      name: 'ไม่ผ่านการตรวจสอบ',
      tone: 'stop',
      next: 'อ่านเหตุผล หากแก้ไขได้ ให้เริ่มจากข้อมูลเดิมและส่งใหม่',
    }
  if (approval) return approvalState(approval.status)
  return {
    name: 'ยังไม่ได้ส่งข้อมูล',
    tone: 'idle',
    next: 'ยอมรับข้อตกลง กรอกข้อมูล แนบเอกสาร แล้วส่งให้ตรวจสอบ',
  }
}

const submissionState = ({ status }: Submission): State =>
  status === 'submitted'
    ? { name: 'รอการตรวจสอบ', tone: 'wait', next: 'ยังแก้ไขไม่ได้จนกว่าจะมีผลการตรวจสอบ' }
    : { name: 'แบบร่าง', tone: 'wait', next: 'ทำให้ครบทุกหมวด แล้วส่งให้ตรวจสอบ' }
