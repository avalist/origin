import type { components } from '@origin/api-client'
import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, expect, test, vi } from 'vitest'
import { App } from './App'
import { fakeApi } from './fake-api'
import { brandId, page } from './test-data'

type Schemas = components['schemas']
type Campaign = Schemas['ReviewedCampaignResponse']

const one = `/api/v1/admin/brands/${brandId}/campaigns/c1`
const decide = `POST ${one}/decide`

const campaign = (values: Partial<Campaign> = {}): Campaign => ({
  id: 'c1',
  brandId,
  brand: { name: 'ดอยทดสอบ', province: 'เชียงราย', slug: 'doi-test' },
  type: 'featured_product',
  status: 'submitted',
  phase: null,
  version: 3,
  products: [
    {
      id: 'p1',
      title: 'กาแฟดอยหนึ่ง',
      revisionId: 'r1',
      category: 'coffee',
      taste: 'fresh',
      notes: 'ส้ม',
    },
  ],
  text: null,
  imageId: null,
  imageAlt: null,
  firstDay: '2027-01-10',
  days: 7,
  lastDay: '2027-01-16',
  sentAt: '2027-01-01T03:00:00Z',
  endedAt: null,
  sharing: 2,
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

/** `server.campaign` is what the server holds. */
function open(path: string) {
  window.history.replaceState(null, '', path)
  const api = fakeApi('active')
  const server = { campaign: campaign() }
  api.answer('GET /api/v1/admin/campaigns', () =>
    page([{ ...server.campaign, brandName: server.campaign.brand?.name }]),
  )
  api.answer(`GET ${one}`, () => Response.json(server.campaign))
  render(<App />)
  return { api, server, user: userEvent.setup() }
}

const button = (name: string) => screen.findByRole('button', { name })

test('returns a waiting request with a reason', async () => {
  const { api, server, user } = open('/campaigns')
  await user.click(await screen.findByRole('link', { name: 'ดอยทดสอบ' }))
  expect(await screen.findByText('มี 2 แคมเปญของแบรนด์อื่นสลับแสดงในช่วงนี้')).toBeVisible()
  expect(screen.getByTitle('ตัวอย่างแคมเปญ')).toBeVisible()

  await user.click(await button('บันทึกผลการตรวจสอบ'))
  await user.click(screen.getByRole('radio', { name: /^ขอให้แก้ไข/ }))
  await user.click(await button('บันทึกผล'))
  const reason = screen.getByLabelText(/^เหตุผลที่เจ้าของแบรนด์จะเห็น/)
  expect(reason).toHaveAccessibleDescription('ใช้อย่างน้อย 10 ตัวอักษร')
  expect(api.calls(decide)).toHaveLength(0)

  await user.type(reason, 'เลือกวันเริ่มหลังปีใหม่')
  api.answer(decide, () => {
    server.campaign = campaign({
      status: 'returned',
      version: 4,
      sharing: null,
      decisions: [
        {
          decision: 'returned',
          reason: 'เลือกวันเริ่มหลังปีใหม่',
          decidedAt: '2027-01-01T04:00:00Z',
        },
      ],
    })
    return new Response(null, { status: 204 })
  })
  await user.click(await button('บันทึกผล'))

  expect(await screen.findByText('บันทึกผลแล้ว: ขอให้แก้ไข')).toBeVisible()
  expect(screen.getByText('เลือกวันเริ่มหลังปีใหม่')).toBeVisible()
  expect(screen.queryByRole('button', { name: 'บันทึกผลการตรวจสอบ' })).not.toBeInTheDocument()
  expect(api.calls(decide).map(({ body }) => body)).toEqual([
    { version: 3, decision: 'returned', reason: 'เลือกวันเริ่มหลังปีใหม่' },
  ])
})

test('says why a refused approval is not possible, and still lets the operator refuse', async () => {
  const { api, server, user } = open(`/campaigns/${brandId}/c1`)
  await user.click(await button('บันทึกผลการตรวจสอบ'))
  await user.click(screen.getByRole('radio', { name: /^อนุมัติ/ }))
  api.answer(decide, () => {
    // Someone hid the product after the page was read.
    server.campaign = campaign({
      products: [
        {
          id: 'p1',
          title: 'กาแฟดอยหนึ่ง',
          revisionId: null,
          category: null,
          taste: null,
          notes: null,
        },
      ],
      sharing: null,
      problems: [{ code: 'product_not_shown', productId: 'p1' }],
    })
    return Response.json({ status: 409, code: 'campaign_not_showable' }, { status: 409 })
  })
  await user.click(await button('บันทึกผล'))

  expect(await screen.findByText('ลูกค้าไม่เห็นสินค้า กาแฟดอยหนึ่ง ตอนนี้')).toBeVisible()
  expect(api.calls(decide)[0]?.body).toEqual({
    version: 3,
    decision: 'approved',
    products: [{ id: 'p1', revisionId: 'r1' }],
  })
  expect(screen.getByRole('radio', { name: /^อนุมัติ/ })).toBeDisabled()

  await user.click(screen.getByRole('radio', { name: /^ไม่อนุมัติ/ }))
  await user.type(screen.getByLabelText(/^เหตุผลที่เจ้าของแบรนด์จะเห็น/), 'สินค้านี้ถูกซ่อนอยู่')
  api.answer(decide, () => {
    server.campaign = campaign({ status: 'refused', version: 4, sharing: null })
    return new Response(null, { status: 204 })
  })
  await user.click(await button('บันทึกผล'))
  expect(api.calls(decide)).toHaveLength(1)
  await user.click(await button('ยืนยันไม่อนุมัติ'))
  expect(await screen.findByText('บันทึกผลแล้ว: ไม่อนุมัติ')).toBeVisible()
})

test('does not approve a product version that the operator has not seen', async () => {
  const { api, server, user } = open(`/campaigns/${brandId}/c1`)
  await user.click(await button('บันทึกผลการตรวจสอบ'))
  await user.click(screen.getByRole('radio', { name: /^อนุมัติ/ }))
  const [product] = campaign().products
  server.campaign = campaign({ products: [{ ...product!, revisionId: 'r2' }] })
  api.refuse(decide, 409, 'campaign_changed')
  await user.click(await button('บันทึกผล'))

  await waitFor(() => expect(screen.getByRole('radio', { name: /^อนุมัติ/ })).toBeDisabled())
  expect(screen.getByText(/เปลี่ยนไปหลังจากเปิดแบบฟอร์มนี้/)).toBeVisible()
  expect(api.calls(decide)).toHaveLength(1)
})

/** Approved with another version of its product than the one that is published now. */
const outdated = (values: Partial<Campaign> = {}) =>
  campaign({
    status: 'approved',
    phase: 'running',
    version: 4,
    products: [{ ...campaign().products[0]!, revisionId: 'r2' }],
    problems: [{ code: 'product_changed', productId: 'p1' }],
    ...values,
  })

test('approves a campaign again with the new version of its product', async () => {
  const { api, server, user } = open('/campaigns?filter=outdated')
  server.campaign = outdated()
  api.answer('GET /api/v1/admin/campaigns?Filter=outdated', () =>
    page([{ ...server.campaign, brandName: 'ดอยทดสอบ' }]),
  )
  await user.click(await screen.findByRole('link', { name: 'ดอยทดสอบ' }))
  expect(await screen.findByText('แคมเปญนี้แสดงบนหน้าแรกไม่ได้ตอนนี้')).toBeVisible()
  expect(screen.getByText('สินค้า กาแฟดอยหนึ่ง มีฉบับใหม่ที่ยังไม่ได้อนุมัติ')).toBeVisible()

  await user.click(await button('อนุมัติอีกครั้งหรือหยุดแคมเปญ'))
  await user.click(screen.getByRole('radio', { name: /^อนุมัติอีกครั้ง/ }))
  api.answer(decide, () => {
    server.campaign = outdated({ version: 5, problems: [] })
    return new Response(null, { status: 204 })
  })
  await user.click(await button('บันทึกผล'))

  expect(await screen.findByText('อนุมัติอีกครั้งแล้ว')).toBeVisible()
  expect(api.calls(decide).map(({ body }) => body)).toEqual([
    { version: 4, decision: 'approved', products: [{ id: 'p1', revisionId: 'r2' }] },
  ])
  expect(screen.queryByText('แคมเปญนี้แสดงบนหน้าแรกไม่ได้ตอนนี้')).not.toBeInTheDocument()
})

test('stops an approved campaign only with a reason and after a question', async () => {
  const { api, server, user } = open(`/campaigns/${brandId}/c1`)
  server.campaign = outdated({ problems: [] })
  await user.click(await button('หยุดแคมเปญ'))
  // Nothing changed, so there is nothing to approve again.
  expect(screen.queryByRole('radio')).not.toBeInTheDocument()
  await user.click(await button('หยุดแคมเปญ'))
  const reason = screen.getByLabelText(/^เหตุผลที่เจ้าของแบรนด์จะเห็น/)
  expect(reason).toHaveAccessibleDescription('ใช้อย่างน้อย 10 ตัวอักษร')

  await user.type(reason, 'ข้อความไม่ตรงกับสินค้า')
  await user.click(await button('หยุดแคมเปญ'))
  expect(screen.getByRole('alertdialog', { name: 'หยุดแคมเปญนี้ใช่ไหม' })).toBeVisible()
  expect(api.calls(decide)).toHaveLength(0)
  api.answer(decide, () => {
    server.campaign = campaign({ status: 'stopped', version: 5, sharing: null })
    return new Response(null, { status: 204 })
  })
  await user.click(await button('ยืนยันหยุดแคมเปญ'))

  expect(await screen.findByText('ผู้ดูแลหยุดแล้ว')).toBeVisible()
  expect(api.calls(decide).map(({ body }) => body)).toEqual([
    { version: 4, decision: 'stopped', reason: 'ข้อความไม่ตรงกับสินค้า' },
  ])
  expect(screen.queryByRole('button', { name: 'หยุดแคมเปญ' })).not.toBeInTheDocument()
})
