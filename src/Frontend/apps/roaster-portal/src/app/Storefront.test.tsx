import type { components } from '@origin/api-client'
import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, expect, test, vi } from 'vitest'
import { App } from './App'
import { access, fakeApi } from './fake-api'

type Schemas = components['schemas']
type Draft = Schemas['StorefrontResponse']

const base = '/api/v1/brand/storefront'
const save = `PUT ${base}/draft`
const upload = `POST ${base}/images`

const empty: Draft = {
  version: 0,
  content: { schemaVersion: 1, theme: { palette: 'cream' }, blocks: [] },
  publicName: 'ดอยทดสอบ',
  palettes: ['cream', 'forest'],
  templates: ['products', 'story', 'gallery'],
  publicationStatus: null,
  publicationFailure: null,
  acknowledgedVersion: null,
  isRestricted: false,
}
const block = (id: string, type: string, values: Partial<Schemas['StorefrontBlock']> = {}) => ({
  id,
  type,
  schemaVersion: 1,
  ...values,
})
const filled: Draft = {
  ...empty,
  version: 3,
  content: {
    schemaVersion: 1,
    theme: { palette: 'cream', template: 'story' },
    blocks: [
      block('b1', 'hero', { heading: 'สวัสดี' }),
      block('b2', 'story', { heading: 'ที่มา', text: 'เริ่มจากไร่เล็ก ๆ' }),
      block('b3', 'products', { productIds: ['p1'] }),
      block('b4', 'contact', { channelIds: ['c1'] }),
    ],
  },
}

beforeEach(() => {
  window.history.replaceState(null, '', '/storefront')
  // jsdom has no layout.
  vi.stubGlobal('matchMedia', () => ({
    matches: true,
    addEventListener: vi.fn(),
    removeEventListener: vi.fn(),
  }))
  Element.prototype.scrollIntoView = vi.fn()
  vi.stubGlobal(
    'URL',
    Object.assign(URL, { createObjectURL: vi.fn(() => 'blob:test'), revokeObjectURL: vi.fn() }),
  )
})

/** The portal of someone who may edit the storefront. Like the server, it stores each save as the next version. */
function open(draft: Draft) {
  const api = fakeApi('active')
  const server = { draft, images: [] as Schemas['StorefrontImageResponse'][] }
  api.answer('GET /api/v1/brand/access', () => access('staff', ['storefront.manage']))
  api.answer(`GET ${base}/draft`, () => server.draft)
  api.answer('GET /api/v1/brand/shop-address', () => ({
    slug: null,
    url: null,
    origin: 'https://shop.example.test',
    canChoose: false,
  }))
  api.answer(`GET ${base}/images`, () => ({ images: server.images, limit: 30 }))
  api.answer(`GET ${base}/products?offset=0&limit=100`, () =>
    ['p1', 'p2'].map((id) => ({
      id,
      revisionId: `${id}-r1`,
      title: `กาแฟ ${id}`,
      category: 'coffee',
      primaryTaste: 'fresh',
      hasCover: false,
    })),
  )
  api.answer(`GET ${base}/channels`, () => [{ id: 'c1', type: 'line', address: 'line.me/doi' }])
  api.answer(save, () => {
    const { version, content } = api.bodies(save).at(-1) as Schemas['SaveStorefrontRequest']
    server.draft = { ...server.draft, version: version + 1, content }
    return server.draft
  })
  render(<App />)
  return { api, server, user: userEvent.setup() }
}

const button = (name: string | RegExp) => screen.findByRole('button', { name })
const lastContent = (api: ReturnType<typeof fakeApi>) =>
  (api.bodies(save).at(-1) as Schemas['SaveStorefrontRequest']).content

test('starts from a template with what the system already knows', async () => {
  const { api, user } = open(empty)
  await user.click(await button('ใช้แบบเน้นเรื่องราว'))

  expect(await screen.findByLabelText('คำทักทาย')).toHaveValue('ยินดีต้อนรับสู่ดอยทดสอบ')
  expect(api.calls(save)).toHaveLength(0)
  await user.click(await button('บันทึก'))
  await waitFor(() => expect(api.calls(save)).toHaveLength(1))

  const { theme, blocks } = lastContent(api)
  expect(theme.template).toBe('story')
  expect(blocks.map(({ type }) => type)).toEqual(['hero', 'story', 'products', 'contact'])
  expect(blocks[2]?.productIds).toEqual(['p1', 'p2'])
  expect(blocks[3]?.channelIds).toEqual(['c1'])
  expect(await screen.findAllByText('บันทึกแล้ว ยังมี 1 ส่วนที่รอใส่ข้อมูล')).not.toHaveLength(0)
})

test('hides a part without losing what is in it', async () => {
  const { api, user } = open(filled)
  const isShown = await screen.findByRole('switch', { name: 'แสดงเรื่องของร้านในหน้าร้าน' })
  await user.click(isShown)
  await user.click(await button('บันทึก'))
  await waitFor(() => expect(api.calls(save)).toHaveLength(1))

  const story = { heading: 'ที่มา', text: 'เริ่มจากไร่เล็ก ๆ' }
  expect(lastContent(api).blocks[1]).toEqual({
    ...block('b2', 'story', story),
    hidden: true,
  })
  await waitFor(() => expect(isShown).toBeEnabled())
  expect(isShown).not.toBeChecked()
  await user.click(await button(/^เรื่องของร้าน/))
  expect(screen.getByLabelText('เรื่องของร้าน')).toHaveValue(story.text)
})

test('adds a picture in place, only after the right to use it is confirmed', async () => {
  const { api, server, user } = open(filled)
  api.answer(upload, () => {
    server.images = [{ id: 'i1', inUse: false }]
    return { id: 'i1' }
  })
  const logo = within(await screen.findByRole('group', { name: 'โลโก้' }))
  const file = new File(['png'], 'logo.png', { type: 'image/png' })
  await user.upload(logo.getByLabelText('ไฟล์ภาพ – โลโก้'), file)
  await user.click(logo.getByRole('button', { name: 'ยังไม่ใช้' }))
  expect(api.calls(upload)).toHaveLength(0)

  await user.upload(logo.getByLabelText('ไฟล์ภาพ – โลโก้'), file)
  expect(api.calls(upload)).toHaveLength(0)
  await user.click(logo.getByRole('button', { name: 'ใช่ ใช้ภาพนี้' }))
  expect(await logo.findByRole('img', { name: 'โลโก้' })).toBeVisible()
  expect((api.bodies(upload)[0] as FormData).get('rightsConfirmed')).toBe('true')

  await user.click(await button('บันทึก'))
  await waitFor(() => expect(api.calls(save)).toHaveLength(1))
  expect(lastContent(api).theme.logoImageId).toBe('i1')
})
