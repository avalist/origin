import type { components } from '@origin/api-client'

type Schemas = components['schemas']
export type Control = Schemas['ActivityControlResponse']
export type Controls = Schemas['StageControlsResponse']

export const brandId = '01234567-89ab-cdef-0123-456789abcdef'

export const page = (items: unknown[], nextCursor: string | null = null) =>
  Response.json({ items, nextCursor })

export const approval = {
  environment: 'test',
  recoveryPeriod: 'period-1',
  gates: ['L1', 'L2'],
  policyVersion: 'policy-1',
  founderName: 'Test Founder',
  authorizedOn: '2026-12-01',
  evidenceReference: 'evidence-1',
  endsOn: null,
  approvedAt: '2026-12-02T03:00:00Z',
  revokedAt: null,
}
export const approved = { status: 'approved', denialReason: null, version: 1, approval }
export const paused = {
  status: 'paused',
  denialReason: 'paused',
  version: 2,
  approval,
  pause: { reason: 'พบปัญหา', alternateChannel: null, pausedAt: '2026-12-31T18:05:00Z' },
}

export const control = (activity: string, values: Partial<Control> = {}): Control => ({
  activity,
  hasBrandScope: false,
  isCaseAccess: false,
  status: 'not_approved',
  denialReason: 'not_approved',
  version: 0,
  approval: null,
  pause: null,
  brands: [],
  ...values,
})

export const controls = (activities: Control[], values: Partial<Controls> = {}) =>
  Response.json({
    environment: 'test',
    recoveryPeriod: 'period-1',
    recoveryHold: 'off',
    ...values,
    activities,
  })

export const brand = (
  values: Partial<Schemas['BrandDetailResponse']> = {},
): Schemas['BrandDetailResponse'] => ({
  id: brandId,
  name: 'ดอยสูง',
  categories: ['coffee'],
  ownerState: 'none',
  ownerEmail: null,
  createdAt: '2026-12-01T03:00:00Z',
  version: 1,
  lastActiveOn: null,
  isInactive: false,
  ownerInvitations: [],
  ...values,
})

export const verification = (
  values: Partial<Schemas['BrandVerificationResponse']> = {},
): Schemas['BrandVerificationResponse'] => ({
  approvedNumber: null,
  agreement: { currentVersion: 1, acceptedAt: null },
  submissions: [],
  channels: [],
  ...values,
})

export const review = (
  values: Partial<Schemas['ReviewResponse']> = {},
): Schemas['ReviewResponse'] => ({
  id: 'submission-2',
  kind: 'submission',
  brandId,
  brandName: 'ดอยสูง',
  at: '2026-12-28T03:00:00Z',
  ...values,
})

export const notice = (
  values: Partial<Schemas['NoticeResponse']> = {},
): Schemas['NoticeResponse'] => ({
  id: 'notice-1',
  title: 'หยุดกิจกรรมแล้ว',
  body: 'บัญชีผู้บริโภคหยุดชั่วคราว',
  activity: 'consumer_accounts',
  template: 'activity_paused',
  brandId: null,
  productId: null,
  occurredAt: '2026-12-28T03:00:00Z',
  readAt: null,
  ...values,
})

export const failedWork = (
  values: Partial<Schemas['FailedWorkResponse']> = {},
): Schemas['FailedWorkResponse'] => ({
  module: 'notification',
  id: 'work-1',
  type: 'notification.email_requested.v1',
  state: 'failed',
  occurredAt: '2026-12-28T03:00:00Z',
  failedAt: '2026-12-28T03:30:00Z',
  attempts: 5,
  errorCode: 'smtp_timeout',
  ...values,
})
