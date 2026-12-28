import type { components } from '@origin/api-client'
import { focusManager } from '@tanstack/react-query'
import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, expect, test, vi } from 'vitest'
import { App } from './App'
import { fakeApi } from './fake-api'
import {
  approval,
  approved,
  brandId,
  control,
  controls,
  page,
  paused,
  type Control,
  type Controls,
} from './test-data'

type Change = components['schemas']['StageHistoryResponse']
type User = ReturnType<typeof userEvent.setup>

const base = '/api/v1/admin/stage-controls'
const reason = 'เหตุผลสำหรับการทดสอบระบบ'
const visitors = 'การเก็บข้อมูลการใช้งานของผู้เยี่ยมชม'
const publishing = 'การเผยแพร่ต่อสาธารณะ'
const accounts = 'บัญชีผู้บริโภค'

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

afterEach(() => {
  focusManager.setFocused(undefined)
  vi.useRealTimers()
})

/**
 * The list, or the page of one activity such as `/visitor_events`. Set `server.activities` to change what the server
 * says next.
 */
function open(path: string, activities: Control[], values: Partial<Controls> = {}) {
  window.history.replaceState(null, '', `/stage-controls${path}`)
  const api = fakeApi('active')
  const server = { activities }
  api.answer(`GET ${base}`, () => controls(server.activities, values))
  for (const { activity } of activities)
    api.answer(`GET ${base}/${activity}/history?Limit=20`, () => page([]))
  const saves = (route: string, next: Control[]) =>
    api.answer(route, () => {
      server.activities = next
      return new Response(null, { status: 204 })
    })
  render(<App />)
  return { api, server, saves, user: userEvent.setup() }
}

const button = (name: string) => screen.findByRole('button', { name })
const statusPart = () => screen.findByRole('region', { name: 'สถานะและการอนุมัติ' })
const outcome = () => screen.getByRole('region', { name: 'สิ่งที่จะเปลี่ยน' })
const setDate = (label: string, value: string) =>
  fireEvent.change(screen.getByLabelText(label), { target: { value } })
const returnToTab = () =>
  act(() => {
    focusManager.setFocused(false)
    focusManager.setFocused(true)
  })

async function fillFounder(user: User, authorizedOn = '2026-12-01') {
  await user.type(screen.getByLabelText('ชื่อผู้ก่อตั้ง'), 'Test Founder')
  setDate('วันที่อนุมัติ', authorizedOn)
  await user.type(screen.getByLabelText('ที่เก็บหลักฐาน'), 'evidence-2')
}
async function fillApproval(user: User) {
  await user.click(screen.getByLabelText('L1'))
  await user.type(screen.getByLabelText('เวอร์ชันของนโยบาย'), 'policy-2')
  await fillFounder(user)
}

test('lists each activity with its status in words, and opens one', async () => {
  const { user } = open('', [
    control('brand_onboarding'),
    control('public_publishing', approved),
    control('visitor_events', paused),
    control('consumer_accounts', { ...approved, status: 'expired' }),
    control('complaint_access', { ...approved, status: 'revoked' }),
  ])

  expect(await screen.findByRole('heading', { level: 1, name: 'ควบคุมกิจกรรม' })).toHaveFocus()
  for (const [name, status] of [
    ['การรับแบรนด์เข้าร่วม', 'ยังไม่อนุมัติ'],
    [publishing, 'อนุมัติแล้ว'],
    [visitors, 'หยุดชั่วคราว'],
    [accounts, 'หมดอายุ'],
    ['ช่องทางร้องเรียน', 'เพิกถอนแล้ว'],
  ] as const) {
    expect(await screen.findByRole('row', { name: new RegExp(name) })).toHaveTextContent(
      `สถานะ: ${status}`,
    )
  }

  await user.click(screen.getByRole('link', { name: visitors }))
  expect(await screen.findByRole('heading', { level: 1, name: visitors })).toHaveFocus()
  // Thai time: already the next day and the next year.
  expect(await statusPart()).toHaveTextContent('1 มกราคม 2570 เวลา 01:05')
})

test('a link from before each activity had its own page still opens the brand', async () => {
  const brand = { ...control('x', paused), brandId, brandName: 'ดอยสูง' }
  open(`?activity=public_publishing&brand=${brandId}`, [
    control('public_publishing', { ...approved, hasBrandScope: true, brands: [brand] }),
  ])

  expect(await screen.findByRole('heading', { name: 'เฉพาะแบรนด์ ดอยสูง' })).toHaveFocus()
  expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent(publishing)
  expect(window.location.pathname).toBe('/stage-controls/public_publishing')
})

test('approves with the founder’s statement, by keyboard', async () => {
  const { api, saves, user } = open('/visitor_events', [control('visitor_events')])
  const route = `POST ${base}/visitor_events/approve`
  saves(route, [control('visitor_events', approved)])

  ;(await button(`อนุมัติ – ${visitors}`)).focus()
  await user.keyboard('{Enter}')
  expect(screen.getByRole('heading', { name: 'บันทึกการอนุมัติ' })).toHaveFocus()
  expect(screen.getByRole('form')).toHaveTextContent('ตรวจสอบไม่ได้ว่าผู้ก่อตั้งอนุมัติจริง')
  await user.tab()
  await user.keyboard(' ')
  await user.type(screen.getByLabelText('เวอร์ชันของนโยบาย'), 'policy-2')
  await fillFounder(user)
  // The state before and after can be compared before confirming.
  expect(outcome()).toHaveTextContent(/ยังไม่อนุมัติ.*อนุมัติแล้ว/)
  expect(outcome()).toHaveTextContent('policy-2')
  await user.type(screen.getByLabelText('ที่เก็บหลักฐาน'), '{Enter}')

  expect(await screen.findByText(`บันทึกแล้ว: บันทึกการอนุมัติ – ${visitors}`)).toBeVisible()
  expect(screen.getByRole('heading', { name: 'สถานะและการอนุมัติ' })).toHaveFocus()
  expect(await statusPart()).toHaveTextContent('สถานะ: อนุมัติแล้ว')
  expect(api.calls(route).map((call) => call.body)).toEqual([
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
  const { api, user } = open('/visitor_events', [control('visitor_events')])
  await user.click(await button(`อนุมัติ – ${visitors}`))
  setDate('วันที่อนุมัติ', '2999-01-01')
  setDate('วันสุดท้ายที่มีผล (ไม่บังคับ)', '2020-01-01')

  await user.click(await button('ยืนยันบันทึกการอนุมัติ'))

  const form = screen.getByRole('form')
  for (const problem of [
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

test('pauses with only a reason, and reopens with the founder, dated today in Thailand', async () => {
  // Still the day before in UTC.
  vi.useFakeTimers({ toFake: ['Date'], now: new Date('2026-12-31T18:00:00Z') })
  const { api, saves, user } = open('/public_publishing', [
    control('public_publishing', { ...approved, hasBrandScope: true }),
  ])
  const [pause, reopen] = ['pause', 'reopen'].map(
    (action) => `POST ${base}/public_publishing/${action}`,
  ) as [string, string]
  saves(pause, [control('public_publishing', { ...paused, hasBrandScope: true })])
  saves(reopen, [control('public_publishing', { ...approved, version: 3, hasBrandScope: true })])

  await user.click(await button(`หยุดชั่วคราว – ${publishing}`))
  expect(screen.getByRole('form')).toHaveTextContent('หยุดทุกแบรนด์ในกิจกรรมนี้')
  await user.type(screen.getByLabelText(/^เหตุผล/), reason)
  await user.click(await button('ยืนยันหยุดชั่วคราว'))

  await user.click(await button(`เปิดอีกครั้ง – ${publishing}`))
  await user.type(screen.getByLabelText(/^เหตุผล/), reason)
  await user.click(await button('ยืนยันเปิดอีกครั้ง'))
  expect(await screen.findByText('กรอกชื่อผู้ก่อตั้ง')).toBeVisible()
  await fillFounder(user, '2027-01-01')
  await user.click(await button('ยืนยันเปิดอีกครั้ง'))

  expect(await screen.findByText(`บันทึกแล้ว: เปิดอีกครั้ง – ${publishing}`)).toBeVisible()
  expect(api.calls(pause).map((call) => call.body)).toEqual([
    { brandId: null, reason, alternateChannel: null },
  ])
  expect(api.calls(reopen).map((call) => call.body)).toEqual([
    {
      brandId: null,
      version: 2,
      reason,
      founderName: 'Test Founder',
      authorizedOn: '2027-01-01',
      evidenceReference: 'evidence-2',
    },
  ])
})

test('revokes an approval with a reason', async () => {
  const { api, saves, user } = open('/consumer_accounts', [control('consumer_accounts', approved)])
  const route = `POST ${base}/consumer_accounts/revoke`
  saves(route, [
    control('consumer_accounts', {
      status: 'revoked',
      version: 2,
      approval: { ...approval, revokedAt: '2026-12-28T03:00:00Z' },
    }),
  ])
  await user.click(await button(`เพิกถอนการอนุมัติ – ${accounts}`))
  expect(outcome()).toHaveTextContent(/อนุมัติแล้ว.*เพิกถอนแล้ว/)
  await user.type(screen.getByLabelText(/^เหตุผล/), reason)
  await user.click(await button('ยืนยันเพิกถอนการอนุมัติ'))

  expect(await screen.findByText(`บันทึกแล้ว: เพิกถอนการอนุมัติ – ${accounts}`)).toBeVisible()
  expect(await statusPart()).toHaveTextContent('สถานะ: เพิกถอนแล้ว')
  expect(
    screen.queryByRole('button', { name: `เพิกถอนการอนุมัติ – ${accounts}` }),
  ).not.toBeInTheDocument()
  expect(api.calls(route).map((call) => call.body)).toEqual([{ brandId: null, version: 1, reason }])
})

test('pausing case access asks for a safe alternate channel', async () => {
  const caseAccess = { hasBrandScope: false, isCaseAccess: true }
  const { api, saves, user } = open('/complaint_access', [
    control('complaint_access', { ...approved, ...caseAccess }),
  ])
  const route = `POST ${base}/complaint_access/pause`
  saves(route, [control('complaint_access', { ...paused, ...caseAccess })])
  await user.click(await button('หยุดชั่วคราว – ช่องทางร้องเรียน'))
  await user.type(screen.getByLabelText(/^เหตุผล/), reason)
  await user.click(await button('ยืนยันหยุดชั่วคราว'))
  expect(await screen.findByText(/^ระบุช่องทางอื่น/)).toBeVisible()
  expect(api.calls(route)).toEqual([])

  await user.type(screen.getByLabelText(/^ช่องทางอื่นที่ปลอดภัย/), 'โทรศัพท์')
  await user.click(await button('ยืนยันหยุดชั่วคราว'))

  await waitFor(() =>
    expect(api.calls(route).map((call) => call.body)).toEqual([
      { brandId: null, reason, alternateChannel: 'โทรศัพท์' },
    ]),
  )
})

test('a brand is chosen by name and approved on its own, without the whole activity', async () => {
  const activity = { hasBrandScope: true }
  const { api, saves, user } = open('/public_publishing', [control('public_publishing', activity)])
  api.answer('GET /api/v1/admin/brands?Limit=100', () =>
    page([
      { id: brandId, name: 'ดอยสูง' },
      { id: 'b-2', name: 'Slow Hill' },
    ]),
  )
  const route = `POST ${base}/public_publishing/approve`
  saves(route, [
    control('public_publishing', {
      ...activity,
      brands: [{ ...approved, pause: null, brandId, brandName: 'ดอยสูง' }],
    }),
  ])

  await user.click(await button('เลือกแบรนด์'))
  await user.type(screen.getByLabelText('ค้นหาแบรนด์ด้วยชื่อหรือรหัส'), 'ดอย')
  await user.click(await button('ดอยสูง'))
  await user.click(await button(`อนุมัติ – ${publishing} แบรนด์ ดอยสูง`))
  await fillApproval(user)
  // This opens the brand at once, although the activity itself is not approved.
  expect(outcome()).toHaveTextContent(/ยังไม่อนุมัติ.*อนุมัติแล้ว/)
  await user.click(await button('ยืนยันบันทึกการอนุมัติ'))

  expect(await screen.findByText(`บันทึกแล้ว: บันทึกการอนุมัติ – ${publishing} · ดอยสูง`)).toBeVisible()
  expect(api.calls(route)).toHaveLength(1)
  expect(api.calls(route)[0]?.body).toMatchObject({ brandId, version: 0 })
})

test('says that a brand keeps working when only its own approval is revoked', async () => {
  const brand = { ...approved, pause: null, brandId, brandName: 'ดอยสูง' }
  const { user } = open(`/public_publishing?brand=${brandId}`, [
    control('public_publishing', { ...approved, hasBrandScope: true, brands: [brand] }),
  ])
  await user.click(await button(`เพิกถอนการอนุมัติ – ${publishing} แบรนด์ ดอยสูง`))

  expect(screen.getByRole('form')).toHaveTextContent('แบรนด์นี้จึงยังทำงานได้')
  expect(outcome()).not.toHaveTextContent('เพิกถอนแล้ว')
})

test('a change from an old page is refused, keeps its text and can be checked again', async () => {
  const { api, server, user } = open('/consumer_accounts', [control('consumer_accounts', approved)])
  const route = `POST ${base}/consumer_accounts/approve`
  await user.click(await button(`อนุมัติ – ${accounts}`))
  await fillApproval(user)

  // Someone else pauses it, and the page refreshes by itself while the form is open.
  server.activities = [control('consumer_accounts', paused)]
  returnToTab()
  await waitFor(async () => expect(await statusPart()).toHaveTextContent('เหตุผลที่หยุด'))
  api.refuse(route, 409, 'stage_changed')
  await user.click(await button('ยืนยันบันทึกการอนุมัติ'))

  expect(await screen.findByRole('alert')).toHaveTextContent('ตรวจสอบสถานะล่าสุดด้านบน')
  expect(screen.getByLabelText('เวอร์ชันของนโยบาย')).toHaveValue('policy-2')
  expect(screen.getByLabelText('L1')).toBeChecked()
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
  const { api, server, user } = open('/consumer_accounts', [control('consumer_accounts', approved)])
  await user.click(await button(`เพิกถอนการอนุมัติ – ${accounts}`))
  await user.type(screen.getByLabelText(/^เหตุผล/), reason)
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
  expect(screen.getByLabelText(/^เหตุผล/)).toHaveValue(reason)
})

test('shows the history of one activity, page by page, with the names of its brands', async () => {
  const brand = { ...control('x', paused), brandId, brandName: 'ดอยสูง' }
  const { api, user } = open('/public_publishing', [
    control('public_publishing', { hasBrandScope: true, brands: [brand] }),
  ])
  const history = `GET ${base}/public_publishing/history`
  api.answer(`${history}?Limit=20`, () =>
    page([change('a', { reason: 'พบปัญหา', brandId })], 'next'),
  )
  api.answer(`${history}?Cursor=next&Limit=20`, () =>
    page([
      change('b', {
        change: 'approved',
        founderName: 'Test Founder',
        authorizedOn: '2026-12-01',
      }),
    ]),
  )

  const section = within(await screen.findByRole('region', { name: 'ประวัติ' }))
  expect(await section.findByText(`ดอยสูง (${brandId})`)).toBeVisible()
  await user.click(await button('ดูรายการก่อนหน้า'))

  expect(await section.findByText('Test Founder, 1 ธันวาคม 2569')).toBeVisible()
  expect(section.getAllByRole('listitem')).toHaveLength(2)
  expect(screen.queryByRole('button', { name: 'ดูรายการก่อนหน้า' })).not.toBeInTheDocument()
})

test('explains a recovery hold, and an approval from before the restore', async () => {
  open('/visitor_events', [control('visitor_events', { ...approved, status: 'not_approved' })], {
    recoveryHold: 'on',
    recoveryPeriod: 'period-2',
  })
  expect(await screen.findByRole('alert')).toHaveTextContent('ทุกกิจกรรมถูกระงับ')
  expect(await statusPart()).toHaveTextContent('จึงใช้ที่นี่ไม่ได้')
})

test('a failed load can be retried, and a failed refresh keeps the last status with a warning', async () => {
  const { api, user } = open('/visitor_events', [control('visitor_events', approved)])
  api.fail(`GET ${base}`)
  expect(await screen.findByRole('alert')).toHaveTextContent('trace-1')

  api.answer(`GET ${base}`, () => controls([control('visitor_events', approved)]))
  await user.click(await button('ลองอีกครั้ง'))
  expect(await statusPart()).toHaveTextContent('สถานะ: อนุมัติแล้ว')
  expect(screen.queryByRole('alert')).not.toBeInTheDocument()

  api.fail(`GET ${base}`)
  returnToTab()
  expect(await screen.findByRole('alert')).toHaveTextContent('อาจไม่ตรงกับตอนนี้')
  expect(await statusPart()).toHaveTextContent('สถานะ: อนุมัติแล้ว')
})

test('a session that ended while saving leads to sign-in', async () => {
  const { api, user } = open('/consumer_accounts', [control('consumer_accounts', approved)])
  await user.click(await button(`หยุดชั่วคราว – ${accounts}`))
  await user.type(screen.getByLabelText(/^เหตุผล/), reason)
  api.expire()
  api.refuse(`POST ${base}/consumer_accounts/pause`, 401, 'authentication_required')
  api.refuse(`GET ${base}`, 401, 'authentication_required')

  await user.click(await button('ยืนยันหยุดชั่วคราว'))

  expect(await screen.findByRole('heading', { level: 1, name: 'เข้าสู่ระบบ' })).toBeVisible()
  expect(screen.queryByRole('heading', { name: accounts })).not.toBeInTheDocument()
})
