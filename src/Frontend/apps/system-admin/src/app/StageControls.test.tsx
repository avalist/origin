import type { components } from '@origin/api-client'
import { focusManager } from '@tanstack/react-query'
import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { App } from './App'
import { fakeApi } from './fake-api'

type Controls = components['schemas']['StageControlsResponse']
type Control = components['schemas']['ActivityControlResponse']
type Change = components['schemas']['StageHistoryResponse']

const base = '/api/v1/admin/stage-controls'
const brandId = '01234567-89ab-cdef-0123-456789abcdef'
const reason = 'เหตุผลสำหรับการทดสอบระบบ'

const approval = {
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
const pause = { reason: 'พบปัญหา', alternateChannel: null, pausedAt: '2026-12-31T18:05:00Z' }

const control = (activity: string, values: Partial<Control> = {}): Control => ({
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
const approved = { status: 'approved', denialReason: null, version: 1, approval }
const paused = { status: 'paused', denialReason: 'paused', version: 2, approval, pause }

const change = (id: string, values: Partial<Change> = {}): Change => ({
  id,
  occurredAt: '2026-12-31T18:05:00Z',
  operatorId: 'operator-1',
  change: 'paused',
  brandId: null,
  version: 1,
  reason: null,
  alternateChannel: null,
  environment: null,
  recoveryPeriod: null,
  gates: null,
  policyVersion: null,
  founderName: null,
  authorizedOn: null,
  evidenceReference: null,
  endsOn: null,
  ...values,
})

beforeEach(() => window.history.replaceState(null, '', '/stage-controls'))
afterEach(() => {
  focusManager.setFocused(undefined)
  vi.useRealTimers()
})

/** The screen with these activities. Set `activities` to change what the server says next. */
function open(activities: Control[], values: Partial<Controls> = {}) {
  const api = fakeApi('active')
  const server = { activities }
  api.answer(`GET ${base}`, () =>
    Response.json({
      environment: 'test',
      recoveryPeriod: 'period-1',
      recoveryHold: 'off',
      ...values,
      activities: server.activities,
    }),
  )
  const saves = (route: string, next: Control[]) =>
    api.answer(route, () => {
      server.activities = next
      return new Response(null, { status: 204 })
    })
  render(<App />)
  return { api, server, saves, user: userEvent.setup() }
}

const card = (name: string) => screen.findByRole('region', { name })
const button = (name: string) => screen.findByRole('button', { name })
const setDate = (label: string, value: string) =>
  fireEvent.change(screen.getByLabelText(label), { target: { value } })

async function fillFounder(user: ReturnType<typeof userEvent.setup>) {
  await user.type(screen.getByLabelText('ชื่อผู้ก่อตั้ง'), 'Test Founder')
  setDate('วันที่อนุมัติ', '2026-12-01')
  await user.type(screen.getByLabelText('ที่เก็บหลักฐาน'), 'evidence-2')
}

test('opens from the home page and shows each status in words', async () => {
  window.history.replaceState(null, '', '/')
  const { user } = open([
    control('brand_onboarding'),
    control('public_publishing', approved),
    control('visitor_events', paused),
    control('consumer_accounts', { ...approved, status: 'expired' }),
    control('complaint_access', { ...approved, status: 'revoked' }),
  ])

  await user.click(await screen.findByRole('link', { name: 'ควบคุมกิจกรรม' }))

  expect(await screen.findByRole('heading', { level: 1, name: 'ควบคุมกิจกรรม' })).toHaveFocus()
  for (const [name, status] of [
    ['การรับแบรนด์เข้าร่วม', 'ยังไม่อนุมัติ'],
    ['การเผยแพร่ต่อสาธารณะ', 'อนุมัติแล้ว'],
    ['การเก็บข้อมูลการใช้งานของผู้เยี่ยมชม', 'หยุดชั่วคราว'],
    ['บัญชีผู้บริโภค', 'หมดอายุ'],
    ['ช่องทางร้องเรียน', 'เพิกถอนแล้ว'],
  ] as const) {
    expect(await card(name)).toHaveTextContent(`สถานะ: ${status}`)
  }
  // Thai time: already the next day and the next year.
  expect(await card('การเก็บข้อมูลการใช้งานของผู้เยี่ยมชม')).toHaveTextContent('1 มกราคม 2570 เวลา 01:05')
})

test('approves with the founder’s statement, by keyboard', async () => {
  const { api, saves, user } = open([control('visitor_events')])
  saves(`POST ${base}/visitor_events/approve`, [control('visitor_events', approved)])
  const name = 'การเก็บข้อมูลการใช้งานของผู้เยี่ยมชม'

  ;(await button(`อนุมัติ – ${name}`)).focus()
  await user.keyboard('{Enter}')
  expect(screen.getByRole('heading', { name: 'บันทึกการอนุมัติ' })).toHaveFocus()
  expect(screen.getByRole('form')).toHaveTextContent('ตรวจสอบไม่ได้ว่าผู้ก่อตั้งอนุมัติจริง')
  await user.tab()
  await user.keyboard(' ')
  await user.type(screen.getByLabelText('เวอร์ชันของนโยบาย'), 'policy-2')
  await fillFounder(user)
  await user.type(screen.getByLabelText('ที่เก็บหลักฐาน'), '{Enter}')

  expect(await screen.findByText(`บันทึกแล้ว: บันทึกการอนุมัติ – ${name}`)).toBeVisible()
  expect(screen.getByRole('heading', { name })).toHaveFocus()
  expect(await card(name)).toHaveTextContent('สถานะ: อนุมัติแล้ว')
  expect(api.calls(`POST ${base}/visitor_events/approve`).map((call) => call.body)).toEqual([
    {
      brandId: null,
      version: 0,
      gates: ['L1'],
      policyVersion: 'policy-2',
      founderName: 'Test Founder',
      authorizedOn: '2026-12-01',
      evidenceReference: 'evidence-2',
      endsOn: null,
    },
  ])
})

test('an incomplete form names every problem and sends nothing', async () => {
  const { api, user } = open([control('public_publishing', { hasBrandScope: true })])
  await user.click(await button('อนุมัติ – การเผยแพร่ต่อสาธารณะ'))
  setDate('วันที่อนุมัติ', '2999-01-01')
  setDate('วันสุดท้ายที่มีผล (ไม่บังคับ)', '2020-01-01')

  await user.click(await button('ยืนยันบันทึกการอนุมัติ'))

  const form = screen.getByRole('form')
  for (const problem of [
    'เลือกขอบเขต',
    'เลือกอย่างน้อย 1 ข้อ',
    'กรอกเวอร์ชันของนโยบาย',
    'กรอกชื่อผู้ก่อตั้ง',
    'ต้องเป็นวันนี้หรือก่อนหน้า',
    'ต้องเป็นวันนี้หรือหลังจากนี้',
    'ระบุว่าหลักฐานอยู่ที่ไหน',
  ]) {
    await waitFor(() => expect(form).toHaveTextContent(problem))
  }
  expect(screen.getByLabelText('ชื่อผู้ก่อตั้ง')).toHaveAccessibleDescription(/กรอกชื่อผู้ก่อตั้ง/)
  expect(api.sent.filter((call) => call.route.startsWith('POST'))).toEqual([])
})

test('today in Thailand is accepted as the date of authorization', async () => {
  // Still the day before in UTC.
  vi.useFakeTimers({ toFake: ['Date'], now: new Date('2026-12-31T18:00:00Z') })
  const { api, saves, user } = open([control('visitor_events', paused)])
  saves(`POST ${base}/visitor_events/reopen`, [control('visitor_events', approved)])
  await user.click(await button('เปิดอีกครั้ง – การเก็บข้อมูลการใช้งานของผู้เยี่ยมชม'))
  await user.type(screen.getByLabelText(/เหตุผล/), reason)
  await fillFounder(user)
  setDate('วันที่อนุมัติ', '2027-01-01')

  await user.click(await button('ยืนยันเปิดอีกครั้ง'))

  await waitFor(() => expect(api.calls(`POST ${base}/visitor_events/reopen`)).toHaveLength(1))
  expect(api.calls(`POST ${base}/visitor_events/reopen`)[0]?.body).toEqual({
    brandId: null,
    version: 2,
    reason,
    founderName: 'Test Founder',
    authorizedOn: '2027-01-01',
    evidenceReference: 'evidence-2',
  })
})

test('pauses with only a reason, and reopening needs the founder', async () => {
  const name = 'บัญชีผู้บริโภค'
  const { api, saves, user } = open([control('consumer_accounts', approved)])
  saves(`POST ${base}/consumer_accounts/pause`, [control('consumer_accounts', paused)])
  await user.click(await button(`หยุดชั่วคราว – ${name}`))
  expect(screen.queryByLabelText('ชื่อผู้ก่อตั้ง')).not.toBeInTheDocument()
  await user.type(screen.getByLabelText(/เหตุผล/), 'สั้นไป')
  await user.click(await button('ยืนยันหยุดชั่วคราว'))
  expect(await screen.findByText('ใช้อย่างน้อย 10 ตัวอักษร')).toBeVisible()
  await user.type(screen.getByLabelText(/เหตุผล/), reason)
  await user.click(await button('ยืนยันหยุดชั่วคราว'))

  await user.click(await button(`เปิดอีกครั้ง – ${name}`))
  await user.type(screen.getByLabelText(/เหตุผล/), reason)
  await user.click(await button('ยืนยันเปิดอีกครั้ง'))

  expect(await screen.findByText('กรอกชื่อผู้ก่อตั้ง')).toBeVisible()
  expect(api.calls(`POST ${base}/consumer_accounts/pause`).map((call) => call.body)).toEqual([
    { brandId: null, reason: `สั้นไป${reason}`, alternateChannel: null },
  ])
  expect(api.calls(`POST ${base}/consumer_accounts/reopen`)).toHaveLength(0)
})

test('pausing case access asks for a safe alternate channel', async () => {
  const { api, saves, user } = open([
    control('complaint_access', { ...approved, isCaseAccess: true }),
  ])
  saves(`POST ${base}/complaint_access/pause`, [
    control('complaint_access', { ...paused, isCaseAccess: true }),
  ])
  await user.click(await button('หยุดชั่วคราว – ช่องทางร้องเรียน'))
  await user.type(screen.getByLabelText(/เหตุผล/), reason)
  await user.click(await button('ยืนยันหยุดชั่วคราว'))
  expect(await screen.findByText(/^ระบุช่องทางอื่น/)).toBeVisible()
  expect(api.calls(`POST ${base}/complaint_access/pause`)).toHaveLength(0)

  await user.type(screen.getByLabelText(/^ช่องทางอื่นที่ปลอดภัย/), 'โทรศัพท์')
  await user.click(await button('ยืนยันหยุดชั่วคราว'))

  await waitFor(() => expect(api.calls(`POST ${base}/complaint_access/pause`)).toHaveLength(1))
  expect(api.calls(`POST ${base}/complaint_access/pause`)[0]?.body).toEqual({
    brandId: null,
    reason,
    alternateChannel: 'โทรศัพท์',
  })
})

test('a change from an old page is refused, keeps its text and can be checked again', async () => {
  const name = 'บัญชีผู้บริโภค'
  const { api, server, user } = open([control('consumer_accounts', approved)])
  const route = `POST ${base}/consumer_accounts/approve`
  await user.click(await button(`อนุมัติ – ${name}`))
  await user.click(screen.getByLabelText('L1'))
  await user.type(screen.getByLabelText('เวอร์ชันของนโยบาย'), 'policy-2')
  await fillFounder(user)

  // Someone else pauses it, and the page refreshes by itself while the form is open.
  server.activities = [control('consumer_accounts', paused)]
  act(() => {
    focusManager.setFocused(false)
    focusManager.setFocused(true)
  })
  await waitFor(async () => expect(await card(name)).toHaveTextContent('สถานะ: หยุดชั่วคราว'))
  api.refuse(route, 409, 'stage_changed')
  await user.click(await button('ยืนยันบันทึกการอนุมัติ'))

  expect(await screen.findByRole('alert')).toHaveTextContent('ตรวจสอบสถานะล่าสุดด้านบน')
  expect(screen.getByLabelText('เวอร์ชันของนโยบาย')).toHaveValue('policy-2')
  await waitFor(() => expect(screen.getByLabelText('L1')).toBeChecked())
  api.answer(route, () => new Response(null, { status: 204 }))
  await waitFor(async () =>
    expect(await button('ยืนยันบันทึกการอนุมัติ')).not.toHaveAttribute('aria-busy'),
  )
  await user.click(await button('ยืนยันบันทึกการอนุมัติ'))

  await waitFor(() => expect(screen.queryByRole('form')).not.toBeInTheDocument())
  // The first try carried the version that the operator saw, not the one from the refresh.
  expect(api.calls(route).map((call) => (call.body as { version: number }).version)).toEqual([1, 2])
})

test('a change that no longer applies cannot be sent again', async () => {
  const name = 'บัญชีผู้บริโภค'
  const { api, server, user } = open([control('consumer_accounts', approved)])
  await user.click(await button(`เพิกถอนการอนุมัติ – ${name}`))
  await user.type(screen.getByLabelText(/เหตุผล/), reason)
  server.activities = [
    control('consumer_accounts', {
      status: 'revoked',
      version: 2,
      approval: { ...approval, revokedAt: '2026-12-03T00:00:00Z' },
    }),
  ]
  api.refuse(`POST ${base}/consumer_accounts/revoke`, 409, 'stage_changed')

  await user.click(await button('ยืนยันเพิกถอนการอนุมัติ'))

  expect(await screen.findByText(/สถานะล่าสุดไม่ต้องทำรายการนี้แล้ว/)).toBeVisible()
  expect(await button('ยืนยันเพิกถอนการอนุมัติ')).toBeDisabled()
  expect(screen.getByLabelText(/เหตุผล/)).toHaveValue(reason)
  await user.click(await button('ยกเลิก'))
  expect(screen.getByRole('heading', { name })).toHaveFocus()
  expect(screen.queryByRole('button', { name: `เพิกถอนการอนุมัติ – ${name}` })).toBeNull()
})

test('one brand has its own scope, version and actions', async () => {
  const brand = {
    brandId,
    brandName: null,
    ...paused,
    version: 5,
    status: 'paused',
    denialReason: 'brand_paused',
  }
  const { api, saves, user } = open([
    control('public_publishing', { ...approved, hasBrandScope: true, brands: [brand] }),
  ])
  const name = 'การเผยแพร่ต่อสาธารณะ'
  const approve = `POST ${base}/public_publishing/approve`
  saves(approve, [
    control('public_publishing', { ...approved, hasBrandScope: true, brands: [brand] }),
  ])
  await user.click(await button(`อนุมัติ – ${name}`))
  await user.click(screen.getByLabelText('แบรนด์เดียว'))
  await user.type(screen.getByLabelText('รหัสแบรนด์'), 'wrong')
  await user.click(screen.getByLabelText('L2'))
  await user.type(screen.getByLabelText('เวอร์ชันของนโยบาย'), 'policy-2')
  await fillFounder(user)
  await user.click(await button('ยืนยันบันทึกการอนุมัติ'))
  expect(await screen.findByText(/กรอกรหัสแบรนด์ให้ครบ/)).toBeVisible()
  await user.clear(screen.getByLabelText('รหัสแบรนด์'))
  await user.type(screen.getByLabelText('รหัสแบรนด์'), brandId.toUpperCase())
  await user.click(await button('ยืนยันบันทึกการอนุมัติ'))

  await waitFor(() => expect(api.calls(approve)).toHaveLength(1))
  expect(api.calls(approve)[0]?.body).toMatchObject({ brandId, version: 5 })

  // A brand's own button already says which brand it is for.
  await user.click(await button(`เปิดอีกครั้ง – ${name} แบรนด์ ${brandId}`))
  expect(screen.getByRole('form')).toHaveTextContent(brandId)
  expect(screen.queryByLabelText('แบรนด์เดียว')).not.toBeInTheDocument()
})

test('a registered brand is named in its row, form and history', async () => {
  const brand = { ...control('x', paused), brandId, brandName: 'ดอยสูง' }
  const { api, user } = open([
    control('public_publishing', { hasBrandScope: true, brands: [brand] }),
  ])
  api.answer(`GET ${base}/public_publishing/history?Limit=20`, () =>
    Response.json({ items: [change('1', { brandId })], nextCursor: null }),
  )
  const name = 'การเผยแพร่ต่อสาธารณะ'

  await user.click(await button(`ประวัติ – ${name}`))
  expect(await screen.findByText(`ดอยสูง (${brandId})`)).toBeVisible()
  await user.click(await button(`เปิดอีกครั้ง – ${name} แบรนด์ ดอยสูง`))

  expect(screen.getByRole('form')).toHaveTextContent(`ดอยสูง (${brandId})`)
})

test('pausing one activity with brands covers all of them unless one is chosen', async () => {
  const { api, saves, user } = open([
    control('public_publishing', { ...approved, hasBrandScope: true }),
  ])
  const route = `POST ${base}/public_publishing/pause`
  saves(route, [control('public_publishing', { ...paused, hasBrandScope: true })])
  await user.click(await button('หยุดชั่วคราว – การเผยแพร่ต่อสาธารณะ'))
  expect(screen.getByLabelText('ทั้งกิจกรรม ทุกแบรนด์')).toBeChecked()
  await user.type(screen.getByLabelText(/เหตุผล/), reason)
  await user.click(await button('ยืนยันหยุดชั่วคราว'))

  await waitFor(() => expect(api.calls(route)).toHaveLength(1))
  expect(api.calls(route)[0]?.body).toMatchObject({ brandId: null })
})

test('shows the history of one activity, page by page', async () => {
  const { api, user } = open([control('visitor_events', approved), control('consumer_accounts')])
  const history = `GET ${base}/visitor_events/history`
  api.answer(`${history}?Limit=20`, () =>
    Response.json({ items: [change('a', { reason: 'พบปัญหา' })], nextCursor: 'next' }),
  )
  api.answer(`${history}?Cursor=next&Limit=20`, () =>
    Response.json({
      items: [
        change('b', {
          change: 'approved',
          founderName: 'Test Founder',
          authorizedOn: '2026-12-01',
        }),
      ],
      nextCursor: null,
    }),
  )
  api.answer(`GET ${base}/consumer_accounts/history?Limit=20`, () =>
    Response.json({ items: [], nextCursor: null }),
  )
  const name = 'ประวัติ – การเก็บข้อมูลการใช้งานของผู้เยี่ยมชม'

  await user.click(await button(name))
  expect(await screen.findByRole('heading', { name })).toHaveFocus()
  const section = await card(name)
  expect(await within(section).findByText('พบปัญหา')).toBeVisible()
  await user.click(await button('ดูรายการก่อนหน้า'))
  expect(await within(section).findByText('Test Founder, 1 ธันวาคม 2569')).toBeVisible()
  expect(within(section).getAllByRole('listitem')).toHaveLength(2)
  expect(screen.queryByRole('button', { name: 'ดูรายการก่อนหน้า' })).toBeNull()

  await user.click(await button('ประวัติ – บัญชีผู้บริโภค'))
  expect(await screen.findByText('ยังไม่มีการเปลี่ยนแปลง')).toBeVisible()
})

test('explains a recovery hold', async () => {
  open([control('visitor_events', approved)], { recoveryHold: 'on' })
  expect(await screen.findByRole('alert')).toHaveTextContent('ทุกกิจกรรมถูกระงับ')
})

test('says when an approval belongs to another period', async () => {
  open([control('visitor_events', { ...approved, status: 'not_approved' })], {
    recoveryPeriod: 'period-2',
  })
  expect(await screen.findByText(/จึงใช้ที่นี่ไม่ได้/)).toBeVisible()
  expect(screen.queryByRole('alert')).toBeNull()
})

test('a failed load can be retried, and a failed refresh keeps the last status with a warning', async () => {
  const api = fakeApi('active')
  api.fail(`GET ${base}`)
  render(<App />)
  const user = userEvent.setup()
  expect(await screen.findByRole('alert')).toHaveTextContent('trace-1')

  api.answer(`GET ${base}`, () =>
    Response.json({
      environment: 'test',
      recoveryPeriod: 'period-1',
      recoveryHold: 'off',
      activities: [control('visitor_events', approved)],
    }),
  )
  await user.click(await button('ลองอีกครั้ง'))
  const name = 'การเก็บข้อมูลการใช้งานของผู้เยี่ยมชม'
  expect(await card(name)).toHaveTextContent('สถานะ: อนุมัติแล้ว')
  expect(screen.queryByRole('alert')).toBeNull()

  api.fail(`GET ${base}`)
  act(() => {
    focusManager.setFocused(false)
    focusManager.setFocused(true)
  })
  expect(await screen.findByRole('alert')).toHaveTextContent('อาจไม่ตรงกับตอนนี้')
  expect(await card(name)).toHaveTextContent('สถานะ: อนุมัติแล้ว')
})

test('a session that ended while saving leads to sign-in', async () => {
  const { api, user } = open([control('consumer_accounts', approved)])
  await user.click(await button('หยุดชั่วคราว – บัญชีผู้บริโภค'))
  await user.type(screen.getByLabelText(/เหตุผล/), reason)
  api.expire()
  api.refuse(`POST ${base}/consumer_accounts/pause`, 401, 'authentication_required')
  api.refuse(`GET ${base}`, 401, 'authentication_required')

  await user.click(await button('ยืนยันหยุดชั่วคราว'))

  expect(await screen.findByRole('heading', { level: 1, name: 'เข้าสู่ระบบ' })).toBeVisible()
  expect(screen.queryByRole('region', { name: 'บัญชีผู้บริโภค' })).toBeNull()
})
