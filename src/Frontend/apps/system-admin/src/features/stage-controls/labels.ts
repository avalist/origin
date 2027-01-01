import type { StatusTone } from '@origin/ui'

export { formatDate, today } from '../../shared/time'

/** The same names as in the notices that operators receive. */
const activities: Record<string, string> = {
  brand_onboarding: 'การรับแบรนด์เข้าร่วม',
  public_publishing: 'การเผยแพร่ต่อสาธารณะ',
  campaigns: 'แคมเปญ',
  visitor_events: 'การเก็บข้อมูลการใช้งานของผู้เยี่ยมชม',
  consumer_accounts: 'บัญชีผู้บริโภค',
  complaint_access: 'ช่องทางร้องเรียน',
  appeal_access: 'ช่องทางอุทธรณ์',
}

const statuses: Record<string, string> = {
  not_approved: 'ยังไม่อนุมัติ',
  approved: 'อนุมัติแล้ว',
  paused: 'หยุดชั่วคราว',
  expired: 'หมดอายุ',
  revoked: 'เพิกถอนแล้ว',
}

const statusTones: Record<string, StatusTone> = {
  approved: 'ok',
  paused: 'wait',
  expired: 'stop',
  revoked: 'stop',
}

const changes: Record<string, string> = {
  approved: 'อนุมัติ',
  paused: 'หยุดชั่วคราว',
  reopened: 'เปิดอีกครั้ง',
  revoked: 'เพิกถอนการอนุมัติ',
}

// A value from a newer API is shown as it is, so that it is never hidden.
export const activityName = (code: string) => activities[code] ?? code
export const statusName = (code: string) => statuses[code] ?? code
export const statusTone = (code: string) => statusTones[code] ?? 'idle'
export const changeName = (code: string) => changes[code] ?? code
