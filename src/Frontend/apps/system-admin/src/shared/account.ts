import type { AccountApi, AccountTexts } from '@origin/account'
import { api } from './api'

export const accountApi: AccountApi = {
  session: (signal) => api.get('/api/v1/admin/auth/session', { signal }),
  signIn: (body) => api.post('/api/v1/admin/auth/sign-in', { body }),
  verifyCode: (body) => api.post('/api/v1/admin/auth/verify-code', { body }),
  signInWithRecoveryCode: (body) => api.post('/api/v1/admin/auth/recovery-code', { body }),
  startSetup: (body) => api.post('/api/v1/admin/auth/setup', { body }),
  enrollment: (signal) => api.get('/api/v1/admin/auth/enrollment', { signal }),
  completeEnrollment: (body) => api.post('/api/v1/admin/auth/enrollment', { body }),
  signOut: () => api.post('/api/v1/admin/auth/sign-out'),
}

export const accountTexts: AccountTexts = {
  afterRecoveryCodes: 'ไปหน้าผู้ดูแลระบบ',
  errors: {
    brand_unknown: 'ไม่พบแบรนด์นี้ ตรวจสอบรหัสแบรนด์อีกครั้ง',
    stage_changed: 'สถานะของกิจกรรมเปลี่ยนไปแล้ว ตรวจสอบสถานะล่าสุดด้านบน แล้วยืนยันอีกครั้งหากยังต้องการ',
    activity_unavailable: 'ยังบันทึกการอนุมัติไม่ได้ เพราะการตั้งค่าสภาพแวดล้อมหรือช่วงการกู้คืนไม่ถูกต้อง',
  },
}
