import type { components } from '@origin/api-client'
import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, expect, test } from 'vitest'
import { App } from './App'
import { fakeApi } from './fake-api'

type Brand = components['schemas']['BrandDetailResponse']

const base = '/api/v1/admin/brands'
const id = '01234567-89ab-cdef-0123-456789abcdef'
const one = `${base}/${id}`
const invitations = `${one}/owner-invitations`

const invitation = {
  id: 'invitation-1',
  email: 'owner@example.test',
  status: 'pending',
  emailStatus: 'failed',
  expiresAt: '2027-01-04T03:00:00Z',
  createdAt: '2026-12-28T03:00:00Z',
}

const brand = (values: Partial<Brand> = {}): Brand => ({
  id,
  name: 'ดอยสูง',
  categories: ['coffee'],
  ownerState: 'none',
  ownerEmail: null,
  createdAt: '2026-12-01T03:00:00Z',
  version: 1,
  ownerInvitations: [],
  ...values,
})

beforeEach(() => window.history.replaceState(null, '', `/brands/${id}`))

/** The brand page. Set `server.brand` to change what the server says next. */
function open(values: Partial<Brand> = {}) {
  const api = fakeApi('active')
  const server = { brand: brand(values) }
  api.answer(`GET ${one}`, () => Response.json(server.brand))
  const saves = (route: string, next: Partial<Brand> = {}) =>
    api.answer(route, () => {
      server.brand = { ...server.brand, ...next }
      return new Response(null, { status: 204 })
    })
  render(<App />)
  return { api, server, saves, user: userEvent.setup() }
}

const button = (name: string) => screen.findByRole('button', { name })

test('registers a brand from the list, which shows the totals per category', async () => {
  window.history.replaceState(null, '', '/')
  const api = fakeApi('active')
  const items: unknown[] = []
  api.answer(`GET ${base}`, () =>
    Response.json({
      items,
      nextCursor: null,
      categoryTotals: [{ category: 'coffee', brands: items.length }],
    }),
  )
  api.answer(`POST ${base}`, () => {
    items.push(brand())
    return Response.json(brand(), { status: 201 })
  })
  render(<App />)
  const user = userEvent.setup()
  await user.click(await screen.findByRole('link', { name: 'แบรนด์' }))
  expect(await screen.findByText('ยังไม่มีแบรนด์')).toBeVisible()

  await user.click(await button('ลงทะเบียน'))
  expect(await screen.findByText('กรอกชื่อแบรนด์')).toBeVisible()
  expect(screen.getByText('เลือกอย่างน้อย 1 หมวด')).toBeVisible()
  await user.type(screen.getByLabelText('ชื่อแบรนด์'), ' ดอยสูง ')
  await user.click(screen.getByRole('checkbox', { name: 'กาแฟ' }))
  await user.click(await button('ลงทะเบียน'))

  expect(await screen.findByRole('link', { name: 'ดอยสูง' })).toHaveAttribute(
    'href',
    `/brands/${id}`,
  )
  expect(screen.getByRole('region', { name: 'จำนวนแบรนด์ในแต่ละหมวด' })).toHaveTextContent('กาแฟ 1')
  expect(api.calls(`POST ${base}`).map((call) => call.body)).toEqual([
    { name: 'ดอยสูง', categories: ['coffee'] },
  ])
})

test('lists a brand registered while the list was still loading', async () => {
  window.history.replaceState(null, '', '/brands')
  const api = fakeApi('active')
  const items: unknown[] = []
  const list = () => Response.json({ items: [...items], nextCursor: null, categoryTotals: [] })
  // The first answer is read before the brand exists and arrives after it is registered.
  let release: (() => void) | undefined
  api.answer(`GET ${base}`, () => {
    const answer = list()
    if (release) return answer
    return new Promise<Response>((resolve) => (release = () => resolve(answer)))
  })
  api.answer(`POST ${base}`, () => {
    items.push(brand())
    return Response.json(brand(), { status: 201 })
  })
  render(<App />)
  const user = userEvent.setup()

  await user.type(await screen.findByLabelText('ชื่อแบรนด์'), 'ดอยสูง')
  await user.click(screen.getByRole('checkbox', { name: 'กาแฟ' }))
  await user.click(await button('ลงทะเบียน'))
  await screen.findByText('ลงทะเบียน ดอยสูง แล้ว')
  release!()

  expect(await screen.findByRole('link', { name: 'ดอยสูง' })).toBeVisible()
})

test('invites an owner, and says why when onboarding is not allowed', async () => {
  const { api, server, user } = open()
  api.refuse(`POST ${invitations}`, 403, 'activity_unavailable')
  await user.type(await screen.findByLabelText('อีเมลของเจ้าของ'), 'owner@example.test')
  await user.click(await button('ส่งคำเชิญ'))
  expect(await screen.findByRole('alert')).toHaveTextContent('จึงไม่ได้ส่งอีเมล')

  api.answer(`POST ${invitations}`, () => {
    server.brand = brand({ ownerState: 'invited', ownerInvitations: [invitation] })
    return Response.json({ id: invitation.id, expiresAt: invitation.expiresAt }, { status: 201 })
  })
  await user.click(await button('ส่งคำเชิญ'))

  expect(await screen.findByRole('status')).toHaveTextContent('บันทึกคำเชิญถึง owner@example.test')
  expect(screen.getByRole('region', { name: 'คำเชิญเจ้าของ' })).toHaveTextContent('ส่งอีเมลไม่สำเร็จ')
  expect(api.calls(`POST ${invitations}`)[1]?.body).toEqual({
    email: 'owner@example.test',
    reason: null,
  })
})

test('resends a failed invitation, and withdraws it only after a yes', async () => {
  const { api, saves, user } = open({ ownerState: 'invited', ownerInvitations: [invitation] })
  saves(`POST ${invitations}/invitation-1/resend`)
  saves(`POST ${invitations}/invitation-1/revoke`, {
    ownerState: 'none',
    ownerInvitations: [{ ...invitation, status: 'revoked', emailStatus: null }],
  })

  await user.click(await button('ส่งอีกครั้ง – owner@example.test'))
  expect(await screen.findByRole('status')).toHaveTextContent('สร้างลิงก์ใหม่')
  await user.click(await button('ยกเลิกคำเชิญ – owner@example.test'))
  expect(api.calls(`POST ${invitations}/invitation-1/revoke`)).toEqual([])
  await user.click(await button('ยืนยันยกเลิกคำเชิญ'))

  const list = screen.getByRole('region', { name: 'คำเชิญเจ้าของ' })
  expect(await within(list).findByText('ยกเลิกแล้ว')).toBeVisible()
  expect(within(list).queryByRole('button')).not.toBeInTheDocument()
  expect(screen.getByRole('heading', { level: 1 })).toHaveFocus()
})

test('changing the owner needs a reason and a confirmation that names both', async () => {
  const { api, saves, user } = open({ ownerState: 'active', ownerEmail: 'old@example.test' })
  saves(`POST ${invitations}`)
  await user.type(await screen.findByLabelText('อีเมลของเจ้าของ'), 'new@example.test')
  await user.click(await button('ส่งคำเชิญ'))
  expect(await screen.findByText('ใช้อย่างน้อย 10 ตัวอักษร')).toBeVisible()
  await user.type(screen.getByLabelText(/เหตุผล/), 'เจ้าของเดิมส่งมอบกิจการ')
  await user.click(await button('ส่งคำเชิญ'))

  const question = await screen.findByRole('group', { name: /new@example\.test/ })
  expect(question).toHaveAccessibleName(/ดอยสูง.*old@example\.test/)
  expect(api.calls(`POST ${invitations}`)).toEqual([])
  await user.click(await button('ยืนยันส่งคำเชิญ'))

  expect(await screen.findByRole('status')).toHaveTextContent('บันทึกคำเชิญถึง new@example.test')
  expect(api.calls(`POST ${invitations}`)[0]?.body).toEqual({
    email: 'new@example.test',
    reason: 'เจ้าของเดิมส่งมอบกิจการ',
  })
})

test('a stale edit shows the newer details instead of overwriting them', async () => {
  const { api, server, user } = open()
  api.refuse(`PUT ${one}`, 409, 'brand_changed')
  await user.click(await button('แก้ไขรายละเอียด'))
  server.brand = brand({ name: 'ดอยสูงใหม่', version: 2 })
  await user.click(await button('บันทึกรายละเอียด'))

  expect(await screen.findByRole('alert')).toHaveTextContent('ถูกเปลี่ยนไปแล้ว')
  expect(screen.getByLabelText('ชื่อแบรนด์')).toHaveValue('ดอยสูงใหม่')
  await user.click(await button('บันทึกรายละเอียด'))
  expect(api.calls(`PUT ${one}`).map((call) => call.body)).toEqual([
    { name: 'ดอยสูง', categories: ['coffee'], version: 1 },
    { name: 'ดอยสูงใหม่', categories: ['coffee'], version: 2 },
  ])
})
