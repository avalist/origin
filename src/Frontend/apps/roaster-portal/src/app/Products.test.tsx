import type { components } from '@origin/api-client'
import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, expect, test, vi } from 'vitest'
import { App } from './App'
import { access, fakeApi } from './fake-api'

type Schemas = components['schemas']
type Draft = Schemas['DraftResponse']
type Term = Schemas['TaxonomyTermResponse']

const base = '/api/v1/brand/products'
const list = `GET ${base}?offset=0&limit=20`
const read = `GET ${base}/p1`
const save = `PUT ${base}/p1`
const upload = `POST ${base}/p1/images`

const term = (id: string, field: string, label: string, values: Partial<Term> = {}): Term => ({
  id,
  category: 'coffee',
  field,
  code: id,
  label,
  requiresGrind: false,
  retired: false,
  version: 1,
  ...values,
})
const nan = term('nan', 'origin', 'น่าน')
const terms = [
  term('chiang_rai', 'origin', 'เชียงราย'),
  nan,
  term('washed', 'process', 'วอช'),
  term('light', 'roast', 'อ่อน'),
  term('ground', 'format', 'บดแล้ว', { requiresGrind: true }),
  term('whole_bean', 'format', 'เมล็ด'),
  term('fine', 'grind', 'ละเอียด'),
  term('fresh', 'taste', 'สดชื่น'),
  term('sweet', 'taste', 'หอมหวาน'),
  term('floral', 'tag', 'ดอกไม้'),
  term('green', 'type', 'ชาเขียว', { category: 'tea' }),
]

const draft = (values: Partial<Draft> = {}): Draft => ({
  id: 'p1',
  version: 1,
  category: 'coffee',
  title: 'ดอยเช้า',
  description: null,
  claims: null,
  attributes: {},
  variants: [],
  availability: null,
  tastes: [],
  primaryTaste: null,
  tags: [],
  notes: null,
  imageIds: [],
  coverImageId: null,
  missing: ['description', 'origin', 'process', 'roast', 'images', 'tastes', 'variants'],
  retiredTerms: [],
  review: null,
  canPublish: false,
  isRestricted: false,
  ...values,
})
const pack: Draft['variants'][number] = {
  id: 'v1',
  grams: 200,
  format: 'whole_bean',
  grind: null,
  priceThb: '350.00',
  availability: 'available',
}

beforeEach(() => {
  window.history.replaceState(null, '', '/products/p1')
  vi.stubGlobal(
    'URL',
    Object.assign(URL, { createObjectURL: vi.fn(() => 'blob:test'), revokeObjectURL: vi.fn() }),
  )
})

/** The portal of someone who may edit products. Set `server.draft` to change what the server says next. */
function open(values: Partial<Draft> = {}) {
  const api = fakeApi('active')
  const server = { draft: draft(values), terms }
  api.answer('GET /api/v1/brand/access', () => access('staff', ['products.manage']))
  api.answer(`GET ${base}/options`, () => ({
    categories: ['coffee', 'tea'],
    terms: server.terms,
    canCreate: true,
  }))
  api.answer(read, () => server.draft)
  for (const id of ['a', 'b', 'c'])
    api.respond(`GET ${base}/p1/images/${id}`, () => new Response('image'))
  /** Like the server, takes what was sent and answers with the next version. */
  const acceptSaves = () =>
    api.answer(save, () => {
      const { version, ...sent } = api.bodies(save).at(-1) as Schemas['ProductReplacement']
      const variants = sent.variants.map((row, index) => ({ ...row, id: row.id ?? `new-${index}` }))
      server.draft = { ...server.draft, ...sent, variants, version: version + 1 }
      return server.draft
    })
  render(<App />)
  return { api, server, acceptSaves, user: userEvent.setup() }
}

const button = (name: string) => screen.findByRole('button', { name })
const png = () => new File(['png'], 'bag.png', { type: 'image/png' })

test('lists the drafts with what is missing, and creates one to continue with', async () => {
  window.history.replaceState(null, '', '/')
  const { api, user } = open()
  api.answer(list, () => [
    {
      id: 'p9',
      category: 'tea',
      title: 'ชาป่า',
      version: 2,
      updatedAt: '2026-12-29T03:00:00Z',
      availability: 'sold_out',
      missing: ['images', 'tastes'],
      review: null,
    },
  ])
  await user.click(await screen.findByRole('link', { name: 'สินค้า' }))
  const row = await screen.findByRole('row', { name: /ชาป่า/ })
  expect(row).toHaveTextContent('หมดชั่วคราว')
  expect(row).toHaveTextContent('ยังขาด 2 รายการรูปภาพ, รสและรสหลัก')

  api.answer(`POST ${base}`, () => draft())
  await user.click(await button('สร้างแบบร่าง'))
  await user.click(await button('สร้างและกรอกข้อมูลต่อ'))
  expect(await screen.findByText('เลือกหมวด', { selector: 'span' })).toBeVisible()
  await user.type(screen.getByLabelText('ชื่อสินค้า'), 'ดอยเช้า')
  await user.selectOptions(screen.getByLabelText(/^หมวด/), 'coffee')
  await user.click(await button('สร้างและกรอกข้อมูลต่อ'))

  expect(await screen.findByRole('heading', { level: 1, name: 'ดอยเช้า' })).toHaveFocus()
  expect(api.bodies(`POST ${base}`)).toEqual([{ title: 'ดอยเช้า', category: 'coffee' }])
})

test('saves details, a ground pack and tastes together', async () => {
  const { api, acceptSaves, user } = open({ variants: [pack], claims: 'เดิม' })
  acceptSaves()
  const missing = await screen.findByRole('list', { name: 'ข้อมูลที่ยังขาด' })
  await user.click(within(missing).getByRole('button', { name: 'แหล่งปลูก' }))
  const origin = screen.getByLabelText('แหล่งปลูก')
  expect(origin).toHaveFocus()
  expect(within(origin).queryByRole('option', { name: 'ชาเขียว' })).not.toBeInTheDocument()
  await user.selectOptions(origin, 'nan')
  await user.type(screen.getByLabelText('รายละเอียด'), 'หอมดอกไม้')

  await user.click(await button('เพิ่มขนาด'))
  const second = within(screen.getByRole('group', { name: 'ขนาดที่ 2' }))
  expect(second.getByLabelText('น้ำหนัก (กรัม)')).toHaveFocus()
  await user.type(second.getByLabelText('น้ำหนัก (กรัม)'), '200')
  expect(second.queryByLabelText('ระดับการบด')).not.toBeInTheDocument()
  await user.selectOptions(second.getByLabelText('รูปแบบ'), 'ground')
  await user.selectOptions(second.getByLabelText('ระดับการบด'), 'fine')
  await user.type(second.getByLabelText('ราคา (บาท)'), '129.5')
  await user.selectOptions(second.getByLabelText('สถานะขาย'), 'coming_soon')

  await user.click(screen.getByRole('checkbox', { name: 'สดชื่น' }))
  await user.click(screen.getByRole('checkbox', { name: 'หอมหวาน' }))
  await user.selectOptions(screen.getByLabelText('รสหลัก'), 'sweet')
  await user.click(screen.getByRole('checkbox', { name: 'ดอกไม้' }))
  await user.click(await button('บันทึกแบบร่าง'))

  expect(await screen.findByText('บันทึกแบบร่างแล้ว')).toBeVisible()
  expect(api.bodies(save)).toEqual([
    {
      version: 1,
      title: 'ดอยเช้า',
      description: 'หอมดอกไม้',
      claims: 'เดิม',
      attributes: {
        origin: 'nan',
        process: null,
        roast: null,
        type: null,
        processing: null,
        intendedUse: null,
        cacaoOrigin: null,
        cacaoPercentage: null,
      },
      variants: [
        pack,
        {
          id: null,
          grams: 200,
          format: 'ground',
          grind: 'fine',
          priceThb: '129.5',
          availability: 'coming_soon',
        },
      ],
      tastes: ['fresh', 'sweet'],
      primaryTaste: 'sweet',
      tags: ['floral'],
      notes: null,
      imageIds: [],
      coverImageId: null,
    },
  ])
})

test('refuses an incomplete or repeated pack and tastes without a primary', async () => {
  const { api, user } = open({ variants: [pack] })
  await user.click(await button('เพิ่มขนาด'))
  const second = within(screen.getByRole('group', { name: 'ขนาดที่ 2' }))
  await user.type(second.getByLabelText('น้ำหนัก (กรัม)'), '200')
  await user.selectOptions(second.getByLabelText('รูปแบบ'), 'whole_bean')
  await user.type(second.getByLabelText('ราคา (บาท)'), '1.005')
  await user.click(screen.getByRole('checkbox', { name: 'สดชื่น' }))
  await user.click(await button('บันทึกแบบร่าง'))

  expect(await screen.findByText(/ซ้ำกับขนาดก่อนหน้า/)).toBeVisible()
  expect(second.getByLabelText('น้ำหนัก (กรัม)')).toHaveFocus()
  expect(second.getByLabelText('ราคา (บาท)')).toBeInvalid()
  expect(second.getByLabelText('สถานะขาย')).toBeInvalid()
  expect(screen.getByLabelText('รสหลัก')).toBeInvalid()
  expect(api.calls(save)).toHaveLength(0)
})

test('refuses text that is too long, and says so beside the field', async () => {
  const { api, user } = open()
  const description = await screen.findByLabelText('รายละเอียด')
  await user.click(description)
  await user.paste('ก'.repeat(5001))
  await user.click(await button('บันทึกแบบร่าง'))

  expect(await screen.findByText('ใช้ไม่เกิน 5,000 ตัวอักษร')).toBeVisible()
  expect(description).toHaveFocus()
  expect(description).toHaveValue('ก'.repeat(5001))
  expect(api.calls(save)).toHaveLength(0)
})

test('removes a saved pack only after a question and a save', async () => {
  const { api, acceptSaves, user } = open({ variants: [pack] })
  acceptSaves()
  await user.click(await button('นำออก – ขนาดที่ 1'))
  await user.click(await button('นำขนาดออก'))
  expect(screen.queryByRole('group', { name: 'ขนาดที่ 1' })).not.toBeInTheDocument()
  expect(api.calls(save)).toHaveLength(0)
  await user.click(await button('บันทึกแบบร่าง'))

  expect(await screen.findByText('บันทึกแบบร่างแล้ว')).toBeVisible()
  expect(api.bodies(save)).toMatchObject([{ variants: [] }])
})

test('keeps what was typed after a conflict, and loads the newer draft only when agreed', async () => {
  const { api, server, acceptSaves, user } = open()
  const title = await screen.findByLabelText('ชื่อสินค้า')
  await user.clear(title)
  await user.type(title, 'ชื่อของฉัน')
  server.draft = draft({ version: 2, title: 'ชื่อจากแท็บอื่น', description: 'ใหม่' })
  api.refuse(save, 409, 'product_changed')
  await user.click(await button('บันทึกแบบร่าง'))

  const load = await button('โหลดข้อมูลล่าสุด')
  expect(title).toHaveValue('ชื่อของฉัน')
  expect(await button('บันทึกแบบร่าง')).toBeDisabled()
  await user.click(load)
  await user.click(await button('กลับไปแก้ไขต่อ'))
  expect(title).toHaveValue('ชื่อของฉัน')
  await user.click(load)
  await user.click(await button('ทิ้งการแก้ไข'))
  await waitFor(() => expect(title).toHaveValue('ชื่อจากแท็บอื่น'))

  acceptSaves()
  await user.type(title, '!')
  await user.click(await button('บันทึกแบบร่าง'))
  expect(await screen.findByText('บันทึกแบบร่างแล้ว')).toBeVisible()
  expect(api.bodies(save)[1]).toMatchObject({
    version: 2,
    title: 'ชื่อจากแท็บอื่น!',
    description: 'ใหม่',
  })
})

test('shows a retired term until it is replaced, and names a term that was retired meanwhile', async () => {
  const retired = term('old', 'process', 'วิธีเดิม', { retired: true })
  const { api, server, user } = open({
    attributes: { process: 'old' },
    missing: ['process'],
    retiredTerms: [retired],
  })
  expect(await screen.findByLabelText('กระบวนการแปรรูป')).toHaveDisplayValue('วิธีเดิม (เลิกใช้แล้ว)')
  expect(await button('กระบวนการแปรรูป (เลือกแทน “วิธีเดิม” ที่เลิกใช้แล้ว)')).toBeVisible()

  const origin = screen.getByLabelText('แหล่งปลูก')
  await user.selectOptions(origin, 'nan')
  server.terms = terms.filter((other) => other !== nan)
  api.refuse(save, 400, 'validation_failed', {
    'attributes.origin': [{ code: 'product_term_invalid' }],
  })
  await user.click(await button('บันทึกแบบร่าง'))

  expect(await screen.findByText('คำนี้เลือกไม่ได้แล้ว เลือกคำอื่น')).toBeVisible()
  await waitFor(() => expect(origin).toHaveFocus())
  expect(within(origin).queryByRole('option', { name: 'น่าน' })).not.toBeInTheDocument()
})

test('uploads an image after confirming the rights and saving what was typed', async () => {
  const { api, server, acceptSaves, user } = open()
  acceptSaves()
  const input = await screen.findByLabelText('เลือกภาพ')
  expect(await button('อัปโหลดภาพ')).toBeDisabled()
  await user.click(screen.getByRole('checkbox', { name: /มีสิทธิ์ใช้ภาพ/ }))
  await user.upload(input, new File([], 'empty.png', { type: 'image/png' }))
  expect(await screen.findByRole('alert')).toHaveTextContent('ไฟล์นี้ใช้ไม่ได้')
  api.refuse(upload, 503, 'files_unavailable')
  await user.type(screen.getByLabelText('รายละเอียด'), 'ก่อนอัปโหลด')
  await user.upload(input, png())
  expect(await screen.findByText('ตอนนี้ใช้งานไฟล์ไม่ได้ ลองอีกครั้งภายหลัง')).toBeVisible()
  expect(api.bodies(save)).toMatchObject([{ version: 1, description: 'ก่อนอัปโหลด' }])

  api.answer(upload, () => {
    server.draft = { ...server.draft, version: 3, imageIds: ['a'], coverImageId: 'a' }
    return { imageId: 'a', version: 3, coverImageId: 'a' }
  })
  await user.upload(input, png())

  expect(await screen.findByRole('img', { name: 'ภาพที่ 1' })).toBeVisible()
  const form = api.bodies(upload)[1] as FormData
  expect([form.get('rightsConfirmed'), form.get('version')]).toEqual(['true', '2'])
  expect((form.get('file') as File).type).toBe('image/png')
  expect(screen.getByRole('checkbox', { name: /มีสิทธิ์ใช้ภาพ/ })).not.toBeChecked()
  expect(screen.getByLabelText('รายละเอียด')).toHaveValue('ก่อนอัปโหลด')
})

test('orders images by keyboard, chooses the cover and removes an image after a question', async () => {
  const { api, server, acceptSaves, user } = open({ imageIds: ['a', 'b', 'c'], coverImageId: 'a' })
  acceptSaves()
  ;(await button('เลื่อนลง – ภาพที่ 1')).focus()
  await user.keyboard('{Enter}')
  expect(await button('เลื่อนลง – ภาพที่ 2')).toHaveFocus()
  await user.keyboard('{Enter}')
  expect(await button('เลื่อนขึ้น – ภาพที่ 3')).toHaveFocus()
  expect(screen.getByRole('radio', { name: 'ภาพปก – ภาพที่ 3' })).toBeChecked()
  await user.click(screen.getByRole('radio', { name: 'ภาพปก – ภาพที่ 1' }))

  const remove = `DELETE ${base}/p1/images/c?version=2`
  api.answer(remove, () => {
    server.draft = { ...server.draft, version: 3, imageIds: ['b', 'a'] }
    return { imageId: 'c', version: 3, coverImageId: 'b' }
  })
  await user.click(await button('นำออก – ภาพที่ 2'))
  expect(api.calls(save)).toHaveLength(0)
  await user.click(await button('ยืนยันนำภาพออก'))

  expect(await screen.findByText('นำภาพออกแล้ว')).toBeVisible()
  expect(api.bodies(save)).toMatchObject([{ imageIds: ['b', 'c', 'a'], coverImageId: 'b' }])
  expect(api.calls(remove)).toHaveLength(1)
  expect(screen.getAllByRole('radio')).toHaveLength(2)
})

test('takes the draft off the screen once access is lost', async () => {
  const { api, user } = open()
  await user.type(await screen.findByLabelText('รายละเอียด'), 'ลับ')
  api.answer('GET /api/v1/brand/access', () => access('staff'))
  for (const route of [read, save, list, `GET ${base}/options`])
    api.refuse(route, 403, 'permission_denied')
  await user.click(await button('บันทึกแบบร่าง'))

  expect(await screen.findByRole('alert')).toHaveTextContent('ไม่มีสิทธิ์')
  expect(screen.queryByLabelText('ชื่อสินค้า')).not.toBeInTheDocument()
  expect(screen.queryByText('ดอยเช้า')).not.toBeInTheDocument()
  await waitFor(() => {
    const menu = screen.getByRole('navigation', { name: 'เมนูหลัก' })
    expect(within(menu).queryByRole('link', { name: 'สินค้า' })).not.toBeInTheDocument()
  })
})

const use = `GET ${base}/p1/campaign-use`
const publish = `POST ${base}/p1/publish`

/** A published product with a changed draft that is ready to publish. */
function openPublished() {
  const opened = open({
    version: 7,
    missing: [],
    canPublish: true,
    review: {
      id: 'r1',
      number: 1,
      status: 'published',
      reviewCause: null,
      reviewReason: null,
      decisionReason: null,
    },
  })
  opened.api.answer(`GET ${base}/p1/revisions`, () => [])
  opened.api.answer(publish, () => ({ number: 2, status: 'published', reviewCause: null }))
  return opened
}

test('warns before a new version stops a campaign, each time', async () => {
  const { api, user } = openPublished()
  api.answer(use, () => ({ stopsCampaign: true }))
  await user.click(await button('เผยแพร่ฉบับใหม่'))
  expect(await screen.findByText(/^แคมเปญที่มีสินค้านี้จะไม่แสดง/)).toBeVisible()
  await user.click(await button('กลับ'))
  expect(api.calls(publish)).toHaveLength(0)

  await user.click(await button('เผยแพร่ฉบับใหม่'))
  await user.click(await button('ยืนยันเผยแพร่'))
  expect(await screen.findByText('เผยแพร่ฉบับที่ 2 แล้ว')).toBeVisible()
  expect(api.calls(use)).toHaveLength(2)
  expect(api.bodies(publish)).toEqual([{ version: 7 }])
})

test('publishes without a question if no campaign stops', async () => {
  const { api, user } = openPublished()
  api.answer(use, () => ({ stopsCampaign: false }))
  await user.click(await button('เผยแพร่ฉบับใหม่'))
  expect(await screen.findByText('เผยแพร่ฉบับที่ 2 แล้ว')).toBeVisible()
  expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument()
})

test('can publish when it is unknown whether a campaign stops', async () => {
  const { api, user } = openPublished()
  api.refuse(use, 500, 'unexpected')
  await user.click(await button('เผยแพร่ฉบับใหม่'))
  expect(await screen.findByText(/^ตอนนี้ตรวจสอบไม่ได้/)).toBeVisible()
  await user.click(await button('ยืนยันเผยแพร่'))
  expect(await screen.findByText('เผยแพร่ฉบับที่ 2 แล้ว')).toBeVisible()
})
