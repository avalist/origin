import type { components } from '@origin/api-client'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, expect, test, vi } from 'vitest'
import { App } from './App'
import { access, fakeApi } from './fake-api'

type Schemas = components['schemas']
type Campaign = Schemas['CampaignResponse']
type Options = Schemas['CampaignOptionsResponse']

const base = '/api/v1/brand/campaigns'
const one = `${base}/c1`

const openOptions: Options = {
  isOpen: true,
  types: [
    { type: 'product_launch', periods: [7] },
    { type: 'featured_product', periods: [7, 14] },
    { type: 'brand_spotlight', periods: [7, 14] },
  ],
  firstDay: '2027-01-02',
  lastDay: '2027-03-02',
  products: [
    { id: 'p1', title: 'กาแฟดอยหนึ่ง', category: 'coffee', taste: 'fresh' },
    { id: 'p2', title: 'ชาดอยสอง', category: 'tea', taste: 'smooth' },
  ],
  images: [{ id: 'i1', alt: 'ไร่บนดอย' }],
  shared: [
    { type: 'featured_product', taste: 'fresh', day: '2027-01-10', count: 1 },
    { type: 'featured_product', taste: 'fresh', day: '2027-01-12', count: 4 },
    { type: 'featured_product', taste: 'smooth', day: '2027-01-12', count: 9 },
    { type: 'featured_product', taste: 'fresh', day: '2027-01-20', count: 8 },
  ],
  openCount: 1,
  openLimit: 3,
  seasons: [],
}

const campaign = (values: Partial<Campaign> = {}): Campaign => ({
  id: 'c1',
  type: 'featured_product',
  status: 'draft',
  phase: null,
  version: 1,
  products: [{ id: 'p1', title: 'กาแฟดอยหนึ่ง' }],
  text: null,
  imageId: null,
  imageAlt: null,
  firstDay: '2027-01-10',
  days: 7,
  lastDay: '2027-01-16',
  updatedAt: '2027-01-01T03:00:00Z',
  sentAt: null,
  endedAt: null,
  problems: [],
  decisions: [],
  season: null,
  ...values,
})

beforeEach(() => {
  // jsdom has no layout.
  vi.stubGlobal('matchMedia', () => ({
    matches: true,
    addEventListener: vi.fn(),
    removeEventListener: vi.fn(),
  }))
})

/** The portal of the owner. `server.campaign` is what the server holds. */
function open(path: string, held?: Campaign, options: Partial<Options> = {}) {
  window.history.replaceState(null, '', path)
  const api = fakeApi('active')
  const server = { campaign: held }
  api.answer('GET /api/v1/brand/access', () => access('owner'))
  api.answer(`GET ${base}`, () => (server.campaign ? [server.campaign] : []))
  api.answer(`GET ${base}/options`, () => ({ ...openOptions, ...options }))
  api.answer(`GET ${one}`, () => server.campaign)
  api.answer('GET /api/v1/brand/verification/public-preview', () => ({
    facts: { publicName: 'ดอยทดสอบ', province: 'เชียงราย' },
  }))
  api.answer('GET /api/v1/brand/storefront/products?offset=0&limit=100', () => [])
  /** Like the server, stores the change as the next version. */
  const store = (route: string, values: () => Partial<Campaign>) =>
    api.answer(route, () => {
      const before = server.campaign
      server.campaign = { ...campaign(before), ...values(), version: (before?.version ?? 0) + 1 }
      return server.campaign
    })
  render(<App />)
  return { api, server, store, user: userEvent.setup() }
}

const button = (name: string) => screen.findByRole('button', { name })

test('saves an unfinished request, completes it and sends it', async () => {
  const { api, store, user } = open('/campaigns')
  await user.click(await screen.findByRole('link', { name: 'ขอแคมเปญใหม่' }))
  await user.click(await screen.findByRole('radio', { name: /^Featured Product/ }))
  store(`POST ${base}`, () => ({ products: [], firstDay: null, days: null, lastDay: null }))
  await user.click(await button('บันทึก'))
  await waitFor(() => expect(window.location.pathname).toBe('/campaigns/c1'))
  expect(api.bodies(`POST ${base}`)).toEqual([
    {
      type: 'featured_product',
      productIds: [],
      text: null,
      imageId: null,
      firstDay: null,
      days: null,
    },
  ])

  await user.click(await button('ส่งให้ตรวจสอบ'))
  expect(screen.getByLabelText('สินค้า')).toHaveAccessibleDescription('เลือกสินค้า')
  await waitFor(() => expect(screen.getByLabelText('สินค้า')).toHaveFocus())
  await user.selectOptions(screen.getByLabelText('สินค้า'), 'p1')
  await user.click(screen.getByRole('radio', { name: '7 วัน' }))
  fireEvent.change(screen.getByLabelText('วันเริ่ม'), { target: { value: '2027-01-10' } })
  // The day with the most counts, not their sum, and only for the same taste.
  expect(screen.getByText('มี 4 แคมเปญของแบรนด์อื่นสลับแสดงในช่วงนี้')).toBeVisible()
  expect(screen.getByText(/ไม่รับประกันจำนวนครั้งที่แสดง/)).toBeVisible()

  store(`PUT ${one}`, () => campaign())
  store(`POST ${one}/send`, () => ({ status: 'submitted', sentAt: '2027-01-01T04:00:00Z' }))
  await user.click(await button('ส่งให้ตรวจสอบ'))

  expect(await screen.findByText(/^ส่งให้ตรวจสอบแล้ว/)).toBeVisible()
  expect(screen.getByText('รอตรวจสอบ')).toBeVisible()
  expect(api.bodies(`PUT ${one}`)).toEqual([
    {
      version: 1,
      productIds: ['p1'],
      text: null,
      imageId: null,
      firstDay: '2027-01-10',
      days: 7,
    },
  ])
  expect(api.bodies(`POST ${one}/send`)).toEqual([{ version: 2 }])
})

test('keeps what was typed when sending is refused, and says why', async () => {
  const { api, store, user } = open('/campaigns/c1', campaign(), { openCount: 3 })
  await user.click(await screen.findByRole('radio', { name: '14 วัน' }))
  expect(screen.getByText(/ครบ 3 รายการ/)).toBeVisible()
  store(`PUT ${one}`, () => ({ days: 14, lastDay: '2027-01-23' }))
  api.refuse(`POST ${one}/send`, 409, 'campaign_limit')
  await user.click(await button('ส่งให้ตรวจสอบ'))
  expect(await screen.findByRole('alert')).toHaveTextContent('สิ่งที่บันทึกไว้ยังอยู่')
  expect(screen.getByRole('radio', { name: '14 วัน' })).toBeChecked()

  api.refuse(`PUT ${one}`, 409, 'campaign_not_showable', {
    productIds: [{ code: 'campaign_products_invalid' }],
  })
  await user.selectOptions(screen.getByLabelText('สินค้า'), 'p2')
  await user.click(await button('บันทึก'))
  await waitFor(() =>
    expect(screen.getByLabelText('สินค้า')).toHaveAccessibleDescription('เลือกสินค้าที่ลูกค้าเห็นได้ตอนนี้'),
  )
  expect(screen.getByLabelText('สินค้า')).toHaveValue('p2')
})

test('takes an approved campaign back only after the warning', async () => {
  const { api, store, user } = open(
    '/campaigns/c1',
    campaign({
      status: 'approved',
      phase: 'upcoming',
      version: 3,
      decisions: [
        { decision: 'approved', reason: null, decidedAt: '2027-01-01T05:00:00Z' },
        { decision: 'returned', reason: 'เปลี่ยนวันเริ่มก่อน', decidedAt: '2027-01-01T04:00:00Z' },
      ],
    }),
  )
  expect(await screen.findByText('เปลี่ยนวันเริ่มก่อน')).toBeVisible()
  await user.click(await button('นำกลับมาแก้'))
  expect(screen.getByText(/แคมเปญจะไม่ได้รับอนุมัติแล้ว/)).toBeVisible()
  expect(api.calls(`POST ${one}/take-back`)).toHaveLength(0)

  store(`POST ${one}/take-back`, () => ({ status: 'taken_back', phase: null }))
  await user.click(await button('ยืนยันนำกลับมา'))
  expect(await screen.findByLabelText('สินค้า')).toHaveValue('p1')
  expect(api.bodies(`POST ${one}/take-back`)).toEqual([{ version: 3 }])
  expect(screen.getByText('เปลี่ยนวันเริ่มก่อน')).toBeVisible()
})

test('offers only cancelling once a campaign has started, and shows a conflict', async () => {
  const { api, server, store, user } = open(
    '/campaigns/c1',
    campaign({ status: 'approved', phase: 'running', version: 3 }),
  )
  const cancel = await button('ยกเลิกแคมเปญ')
  expect(screen.queryByRole('button', { name: 'นำกลับมาแก้' })).not.toBeInTheDocument()
  api.refuse(`POST ${one}/cancel`, 409, 'campaign_changed')
  server.campaign = { ...server.campaign!, version: 4 }
  await user.click(cancel)
  await user.click(await button('ยืนยันยกเลิก'))
  expect(await screen.findByRole('alert')).toHaveTextContent('แคมเปญนี้เปลี่ยนไปแล้ว')

  store(`POST ${one}/cancel`, () => ({ status: 'cancelled', phase: null }))
  await user.click(await button('ยกเลิกแคมเปญ'))
  await user.click(await button('ยืนยันยกเลิก'))
  expect(await screen.findByText('ยกเลิกแล้ว')).toBeVisible()
  expect(screen.queryByRole('button', { name: 'ยกเลิกแคมเปญ' })).not.toBeInTheDocument()
})

test('keeps the list readable and a draft removable while campaigns are not open', async () => {
  const { api, server, user } = open('/campaigns', campaign(), { isOpen: false })
  expect(await screen.findByText(/ตอนนี้แคมเปญยังไม่เปิด/)).toBeVisible()
  expect(screen.queryByRole('link', { name: 'ขอแคมเปญใหม่' })).not.toBeInTheDocument()
  await user.click(await screen.findByRole('link', { name: 'Featured Product' }))
  expect(await button('ส่งให้ตรวจสอบ')).toBeDisabled()

  api.respond(`DELETE ${one}?version=1`, () => {
    server.campaign = undefined
    return new Response(null, { status: 204 })
  })
  await user.click(await button('ลบแบบร่าง'))
  await user.click(await button('ยืนยันลบ'))
  expect(await screen.findByText('ลบแบบร่างแล้ว')).toBeVisible()
  expect(await screen.findByText('ยังไม่มีแคมเปญ')).toBeVisible()
})

test('says why visitors cannot see an approved campaign, and why an operator stopped it', async () => {
  const { server, user } = open(
    '/campaigns/c1',
    campaign({
      status: 'approved',
      phase: 'running',
      version: 3,
      problems: [{ code: 'product_changed', productId: 'p1' }],
    }),
  )
  expect(await screen.findByText(/^สินค้า กาแฟดอยหนึ่ง มีฉบับใหม่.*คุณไม่ต้องทำอะไร$/)).toBeVisible()

  server.campaign = campaign({
    status: 'stopped',
    version: 4,
    endedAt: '2027-01-11T04:00:00Z',
    decisions: [
      {
        decision: 'stopped',
        reason: 'ข้อความไม่ตรงกับสินค้า',
        decidedAt: '2027-01-11T04:00:00Z',
      },
    ],
  })
  await user.click(screen.getByRole('link', { name: 'แคมเปญทั้งหมด' }))
  await user.click(await screen.findByRole('link', { name: 'Featured Product' }))
  expect(await screen.findByText('ข้อความไม่ตรงกับสินค้า')).toBeVisible()
  expect(screen.getByText('ผู้ดูแลหยุดแล้ว')).toBeVisible()
  expect(screen.queryByRole('button', { name: 'ยกเลิกแคมเปญ' })).not.toBeInTheDocument()
})
