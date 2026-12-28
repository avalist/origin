import type { components } from '@origin/api-client'
import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, expect, test } from 'vitest'
import { App } from './App'
import { fakeApi } from './fake-api'
import { brand, brandId } from './test-data'

type Brand = components['schemas']['BrandDetailResponse']

const base = '/api/v1/admin/brands'
const one = `${base}/${brandId}`
const invitations = `${one}/owner-invitations`

const invitation = {
  id: 'invitation-1',
  email: 'owner@example.test',
  status: 'pending',
  emailStatus: 'failed',
  expiresAt: '2027-01-04T03:00:00Z',
  createdAt: '2026-12-28T03:00:00Z',
}

beforeEach(() => window.history.replaceState(null, '', `/brands/${brandId}`))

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

  await user.click(await button('ลงทะเบียนแบรนด์'))
  expect(screen.getByLabelText('ชื่อแบรนด์')).toHaveFocus()
  await user.click(await button('ลงทะเบียน'))
  expect(await screen.findByText('กรอกชื่อแบรนด์')).toBeVisible()
  expect(screen.getByText('เลือกอย่างน้อย 1 หมวด')).toBeVisible()
  await user.type(screen.getByLabelText('ชื่อแบรนด์'), ' ดอยสูง ')
  await user.click(screen.getByRole('checkbox', { name: 'กาแฟ' }))
  await user.click(await button('ลงทะเบียน'))

  expect(await screen.findByRole('link', { name: 'ดอยสูง' })).toHaveAttribute(
    'href',
    `/brands/${brandId}`,
  )
  expect(screen.getByRole('region', { name: 'จำนวนแบรนด์ในแต่ละหมวด' })).toHaveTextContent('กาแฟ 1')
  expect(api.calls(`POST ${base}`).map((call) => call.body)).toEqual([
    { name: 'ดอยสูง', categories: ['coffee'] },
  ])
  expect(screen.getByRole('heading', { level: 1 })).toHaveFocus()
})

test('finds a brand by name and owner, and says when some brands are not loaded', async () => {
  window.history.replaceState(null, '', '/brands')
  const api = fakeApi('active')
  api.answer(`GET ${base}`, () =>
    Response.json({
      items: [
        brand(),
        brand({ id: 'b-2', name: 'Slow Hill', ownerState: 'active' }),
        brand({ id: 'b-3', name: 'Slow Tea', ownerState: 'none' }),
      ],
      nextCursor: 'next',
      categoryTotals: [],
    }),
  )
  render(<App />)
  const user = userEvent.setup()
  const names = () =>
    within(screen.getByRole('table'))
      .getAllByRole('link')
      .map((link) => link.textContent)

  await user.type(await screen.findByLabelText('ค้นหาชื่อแบรนด์'), 'slow')
  expect(names()).toEqual(['Slow Hill', 'Slow Tea'])
  expect(screen.getByText(/ยังมีแบรนด์ที่ไม่ได้โหลด/)).toBeVisible()
  await user.selectOptions(screen.getByLabelText('กรองตามเจ้าของ'), 'มีเจ้าของแล้ว')
  expect(names()).toEqual(['Slow Hill'])

  await user.type(screen.getByLabelText('ค้นหาชื่อแบรนด์'), 'x')
  await user.click(await button('ล้างการค้นหา'))
  expect(names()).toHaveLength(3)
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

  await user.click(await button('ลงทะเบียนแบรนด์'))
  await user.type(screen.getByLabelText('ชื่อแบรนด์'), 'ดอยสูง')
  await user.click(screen.getByRole('checkbox', { name: 'กาแฟ' }))
  await user.click(await button('ลงทะเบียน'))
  await screen.findByText('ลงทะเบียน ดอยสูง แล้ว')
  release!()

  expect(await screen.findByRole('link', { name: 'ดอยสูง' })).toBeVisible()
})

test('invites an owner, and says why when onboarding is not allowed', async () => {
  const { api, server, user } = open()
  api.refuse(`POST ${invitations}`, 403, 'activity_unavailable')
  await user.click(await button('เชิญเจ้าของ'))
  expect(screen.getByLabelText('อีเมลของเจ้าของ')).toHaveFocus()
  await user.type(screen.getByLabelText('อีเมลของเจ้าของ'), 'owner@example.test')
  await user.click(await button('ส่งคำเชิญ'))
  expect(await screen.findByRole('alert')).toHaveTextContent('จึงไม่ได้ส่งอีเมล')

  api.answer(`POST ${invitations}`, () => {
    server.brand = brand({ ownerState: 'invited', ownerInvitations: [invitation] })
    return Response.json({ id: invitation.id, expiresAt: invitation.expiresAt }, { status: 201 })
  })
  await user.click(await button('ส่งคำเชิญ'))

  expect(await screen.findByText('บันทึกคำเชิญถึง owner@example.test แล้ว')).toBeVisible()
  expect(await screen.findByRole('table', { name: 'คำเชิญเจ้าของ' })).toHaveTextContent(
    'ส่งอีเมลไม่สำเร็จ',
  )
  expect(screen.queryByRole('form')).not.toBeInTheDocument()
  expect(api.calls(`POST ${invitations}`)[1]?.body).toEqual({
    email: 'owner@example.test',
    reason: null,
  })
})

test('resends a failed invitation, and withdraws it only after a yes', async () => {
  const { api, saves, user } = open({ ownerState: 'invited', ownerInvitations: [invitation] })
  const revoke = `POST ${invitations}/invitation-1/revoke`
  saves(`POST ${invitations}/invitation-1/resend`)
  saves(revoke, {
    ownerState: 'none',
    ownerInvitations: [{ ...invitation, status: 'revoked', emailStatus: null }],
  })

  await user.click(await button('ส่งอีกครั้ง – owner@example.test'))
  expect(await screen.findByText('สร้างลิงก์ใหม่ให้ owner@example.test แล้ว')).toBeVisible()
  await user.click(await button('ยกเลิกคำเชิญ – owner@example.test'))
  await user.click(await button('เก็บคำเชิญไว้'))
  expect(api.calls(revoke)).toEqual([])

  await user.click(await button('ยกเลิกคำเชิญ – owner@example.test'))
  await user.click(await button('ยืนยันยกเลิกคำเชิญ'))
  expect(await screen.findByText('ยกเลิกคำเชิญของ owner@example.test แล้ว')).toBeVisible()
  const list = within(screen.getByRole('table', { name: 'คำเชิญเจ้าของ' }))
  expect(await list.findByText('ยกเลิกแล้ว')).toBeVisible()
  expect(list.queryByRole('button')).not.toBeInTheDocument()
  expect(screen.getByRole('heading', { level: 1 })).toHaveFocus()
})

test('changing the owner needs a reason and a confirmation that names both', async () => {
  const { api, saves, user } = open({ ownerState: 'active', ownerEmail: 'old@example.test' })
  saves(`POST ${invitations}`)
  await user.click(await button('เปลี่ยนเจ้าของ'))
  await user.type(screen.getByLabelText('อีเมลของเจ้าของใหม่'), 'new@example.test')
  await user.click(await button('ส่งคำเชิญ'))
  expect(await screen.findByText('ใช้อย่างน้อย 10 ตัวอักษร')).toBeVisible()
  await user.type(screen.getByLabelText(/^เหตุผล/), 'เจ้าของเดิมส่งมอบกิจการ')
  await user.click(await button('ส่งคำเชิญ'))

  const question = await screen.findByRole('alertdialog', { name: /ดอยสูง/ })
  expect(question).toHaveTextContent(/new@example\.test.*old@example\.test/)
  expect(api.calls(`POST ${invitations}`)).toEqual([])
  await user.click(await button('ยืนยันส่งคำเชิญ'))

  expect(await screen.findByText('บันทึกคำเชิญถึง new@example.test แล้ว')).toBeVisible()
  expect(api.calls(`POST ${invitations}`).map((call) => call.body)).toEqual([
    { email: 'new@example.test', reason: 'เจ้าของเดิมส่งมอบกิจการ' },
  ])
})

test('a stale edit keeps what was typed beside the newer value, and saves on the newer version', async () => {
  const { api, server, saves, user } = open()
  api.refuse(`PUT ${one}`, 409, 'brand_changed')
  await user.click(await button('แก้ไข – ข้อมูลทั่วไป'))
  const name = screen.getByLabelText('ชื่อแบรนด์')
  await user.clear(name)
  await user.type(name, 'ดอยของฉัน')
  // Someone else changed the same name, and a field that is not touched here.
  server.brand = brand({ name: 'ดอยสูงใหม่', categories: ['coffee', 'tea'], version: 2 })
  await user.click(await button('บันทึก'))

  expect(await screen.findByRole('alert')).toHaveTextContent('ถูกเปลี่ยนไปแล้ว')
  expect(await screen.findByText(/^ค่าล่าสุดในระบบ/)).toHaveTextContent('ดอยสูงใหม่')
  expect(name).toHaveValue('ดอยของฉัน')
  expect(screen.getByRole('checkbox', { name: 'ชา' })).toBeChecked()

  saves(`PUT ${one}`, { name: 'ดอยของฉัน', version: 3 })
  await user.click(await button('บันทึก'))
  expect(await screen.findByText('บันทึกข้อมูลของ ดอยของฉัน แล้ว')).toBeVisible()
  expect(api.calls(`PUT ${one}`).map((call) => call.body)).toEqual([
    { name: 'ดอยของฉัน', categories: ['coffee'], version: 1 },
    { name: 'ดอยของฉัน', categories: ['coffee', 'tea'], version: 2 },
  ])
})

test('asks before anything unsaved is lost, by another form or another page', async () => {
  const { user } = open()
  await user.click(await button('แก้ไข – ข้อมูลทั่วไป'))
  await user.type(screen.getByLabelText('ชื่อแบรนด์'), 'ใหม่')

  await user.click(await button('เชิญเจ้าของ'))
  await user.click(await button('กลับไปแก้ไขต่อ'))
  await user.click(screen.getByRole('link', { name: 'แบรนด์ทั้งหมด' }))
  expect(await screen.findByRole('alertdialog')).toBeVisible()
  await user.click(await button('กลับไปแก้ไขต่อ'))
  expect(screen.getByLabelText('ชื่อแบรนด์')).toHaveValue('ดอยสูงใหม่')
  expect(window.location.pathname).toBe(`/brands/${brandId}`)

  await user.click(screen.getByRole('link', { name: 'แบรนด์ทั้งหมด' }))
  await user.click(await button('ทิ้งการแก้ไข'))
  expect(await screen.findByRole('heading', { level: 1, name: 'แบรนด์' })).toBeVisible()
  expect(window.location.pathname).toBe('/brands')
})
