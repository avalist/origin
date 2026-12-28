import type { AccountApi, AccountTexts } from '@origin/account'
import { api } from './api'

export const accountApi: AccountApi = {
  session: (signal) => api.get('/api/v1/brand/auth/session', { signal }),
  signIn: (body) => api.post('/api/v1/brand/auth/sign-in', { body }),
  verifyCode: (body) => api.post('/api/v1/brand/auth/verify-code', { body }),
  signInWithRecoveryCode: (body) => api.post('/api/v1/brand/auth/recovery-code', { body }),
  startSetup: (body) => api.post('/api/v1/brand/auth/setup', { body }),
  enrollment: (signal) => api.get('/api/v1/brand/auth/enrollment', { signal }),
  completeEnrollment: (body) => api.post('/api/v1/brand/auth/enrollment', { body }),
  signOut: () => api.post('/api/v1/brand/auth/sign-out'),
}

export const accountTexts: AccountTexts = {
  afterRecoveryCodes: 'ไปต่อ',
  errors: {
    invitation_invalid: 'ลิงก์คำเชิญนี้ใช้ไม่ได้ ขอให้ผู้ที่เชิญคุณส่งคำเชิญใหม่',
    invitation_not_for_account: 'คำเชิญนี้ส่งถึงอีเมลอื่น',
    account_unavailable: 'บัญชีนี้เข้าร่วมไม่ได้ กรุณาติดต่อผู้ที่เชิญคุณ',
    activity_unavailable: 'ตอนนี้ยังเชิญหรือตอบรับคำเชิญไม่ได้ กรุณาติดต่อผู้ดูแลระบบ',
    invitation_pending: 'มีคำเชิญถึงอีเมลนี้รออยู่แล้ว ส่งอีกครั้งหรือยกเลิกคำเชิญเดิมได้',
    invitation_unknown: 'คำเชิญนี้สิ้นสุดแล้ว',
    invitation_limit: 'ส่งอีเมลเชิญครบ 10 ฉบับใน 24 ชั่วโมงแล้ว ลองใหม่ภายหลัง',
    team_limit: 'เชิญเพิ่มไม่ได้ ทีมงานรวมคำเชิญที่รออยู่มีได้ไม่เกิน 20 คน',
    member_changed: 'สิทธิ์ของคนนี้ถูกเปลี่ยนไปแล้ว ตรวจสอบสิทธิ์ล่าสุด แล้วบันทึกอีกครั้งหากยังต้องการ',
    member_unknown: 'คนนี้ไม่อยู่ในทีมแล้ว',
  },
}
