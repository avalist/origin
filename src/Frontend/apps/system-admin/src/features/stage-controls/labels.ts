import type { StatusTone } from '@origin/ui'
import { timeZone } from '../../shared/time'

/** The same names as in the notices that operators receive. */
const activities: Record<string, string> = {
  brand_onboarding: 'การรับแบรนด์เข้าร่วม',
  public_publishing: 'การเผยแพร่ต่อสาธารณะ',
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

const date = new Intl.DateTimeFormat('th-TH', { dateStyle: 'long', timeZone })

/** Takes a calendar date, such as 2026-12-28. */
export function formatDate(value: string) {
  const day = new Date(`${value}T00:00:00+07:00`)
  // A year that is still being typed can be out of range.
  return Number.isNaN(day.getTime()) ? value : date.format(day)
}

/** Today in Thailand, which decides what the server accepts, as 2026-12-28. */
export function today() {
  const parts = new Intl.DateTimeFormat('en-US-u-ca-gregory-nu-latn', {
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    timeZone,
  }).formatToParts(new Date())
  const part = (type: string) => parts.find((item) => item.type === type)?.value
  return `${part('year')}-${part('month')}-${part('day')}`
}
