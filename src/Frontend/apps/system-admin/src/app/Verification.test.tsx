import type { components } from '@origin/api-client'
import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { App } from './App'
import { fakeApi } from './fake-api'
import { brand, brandId, page, review, verification } from './test-data'

type Schemas = components['schemas']
type Verification = Schemas['BrandVerificationResponse']
type Submission = Schemas['ReviewedSubmissionResponse']
type Channel = Schemas['BrandChannelResponse']

const one = `/api/v1/admin/brands/${brandId}`
const read = `GET ${one}/verification`
const decide = `POST ${one}/verification/submissions/submission-2/decide`
const withdraw = `POST ${one}/verification/withdraw`
const startReview = `POST ${one}/channels/channel-1/review`
const decideChannel = `POST ${one}/channels/channel-1/decide`
const accepted = { currentVersion: 1, acceptedAt: '2026-12-20T03:00:00Z' }
const reason = 'ที่อยู่ไม่ตรงกับเอกสารที่แนบมา'

const details: Schemas['SubmissionDetails'] = {
  sellerType: 'company',
  legalName: 'บริษัท ดอยทดสอบ จำกัด',
  registrationNumber: '0105500000000',
  categories: ['coffee'],
  roles: ['maker'],
  addressLine: '1 ถนนทดสอบ',
  subdistrict: 'สุเทพ',
  district: 'เมือง',
  province: 'เชียงใหม่',
  postalCode: '50200',
  fullAddressIsPublic: false,
  contactName: 'ผู้ติดต่อ ทดสอบ',
  contactEmail: 'contact@example.test',
  contactPhone: '0800000000',
  publicName: 'ดอยทดสอบ',
  publicEmail: null,
  publicPhone: null,
}

const file = (values: Partial<Schemas['DocumentResponse']> = {}) => ({
  fileId: 'file-1',
  type: 'identity',
  state: 'stored',
  contentType: 'application/pdf',
  size: 2048,
  addedAt: '2026-12-20T03:00:00Z',
  ...values,
})

/** Version 2, which waits. */
const waiting = (values: Partial<Submission> = {}): Submission => ({
  id: 'submission-2',
  number: 2,
  status: 'submitted',
  version: 4,
  details,
  documents: [file()],
  contentRightsConfirmed: true,
  checklistVersion: 2,
  agreementVersion: 1,
  submittedBy: 'owner-1',
  submittedAt: '2026-12-28T03:00:00Z',
  decidedBy: null,
  decidedAt: null,
  decisionReason: null,
  approval: null,
  ...values,
})

const approved = (values: Partial<Submission> = {}) =>
  waiting({
    id: 'submission-1',
    number: 1,
    status: 'approved',
    decidedBy: 'operator-7',
    decidedAt: '2026-12-21T03:00:00Z',
    approval: {
      status: 'valid',
      startedAt: '2026-12-21T03:00:00Z',
      endedAt: null,
      endedBy: null,
      endReason: null,
    },
    ...values,
  })

/** Nobody has ever put it into review. */
const channel = (values: Partial<Channel> = {}): Channel => ({
  id: 'channel-1',
  type: 'website',
  address: 'https://doi.example.com/shop',
  status: 'live',
  version: 1,
  reviewCause: null,
  reviewReason: null,
  reviewBy: null,
  reviewAt: null,
  decidedBy: null,
  decidedAt: null,
  decisionReason: null,
  otherBrands: [],
  ...values,
})
const inReview = (values: Partial<Channel> = {}) =>
  channel({
    status: 'review',
    version: 2,
    reviewCause: 'duplicate_address',
    reviewAt: '2026-12-28T03:00:00Z',
    otherBrands: [{ id: 'brand-9', name: 'Slow Hill' }],
    ...values,
  })

beforeEach(() => window.history.replaceState(null, '', `/brands/${brandId}/verification`))
afterEach(() => vi.restoreAllMocks())

/** The verification page of a brand. Set `server.data` to change what the server says next. */
function open(values: Partial<Verification> = {}) {
  const api = fakeApi('active')
  const server: { data: Verification; facts: Schemas['PublicBrandFacts'] | null } = {
    data: verification({ agreement: accepted, ...values }),
    facts: null,
  }
  api.answer(`GET ${one}`, () => Response.json(brand()))
  api.answer(read, () => Response.json(server.data))
  api.answer(`GET ${one}/public-preview`, () => Response.json({ facts: server.facts }))
  /** Saves, after which the server says something else. */
  const saves = (route: string, next: Partial<Verification>) =>
    api.answer(route, () => {
      server.data = { ...server.data, ...next }
      return new Response(null, { status: 204 })
    })
  const bodies = (route: string) => api.calls(route).map(({ body }) => body)
  render(<App />)
  return { api, server, saves, bodies, user: userEvent.setup() }
}

const button = (name: string | RegExp) => screen.findByRole('button', { name })
const part = (name: string) => screen.findByRole('region', { name })
const reasonField = () => screen.getByLabelText(/^เหตุผลที่เจ้าของแบรนด์จะเห็น/)

test('lists what waits, leads to the brand, and keeps a filter in the address', async () => {
  window.history.replaceState(null, '', '/reviews')
  const api = fakeApi('active')
  api.answer('GET /api/v1/admin/reviews', () =>
    page([review(), review({ id: 'channel-1', kind: 'channel', brandName: 'Slow Hill' })]),
  )
  api.answer('GET /api/v1/admin/reviews?Filter=agreement_missing', () => page([]))
  render(<App />)
  const user = userEvent.setup()

  const table = within(await screen.findByRole('table', { name: 'รอการตรวจสอบ' }))
  expect(table.getByRole('row', { name: /Slow Hill/ })).toHaveTextContent('ช่องทาง')
  expect(table.getByRole('link', { name: 'ดอยสูง' })).toHaveAttribute(
    'href',
    `/brands/${brandId}/verification`,
  )

  await user.selectOptions(screen.getByLabelText('แสดงรายการ'), 'ยังไม่ยอมรับข้อตกลงฉบับปัจจุบัน')
  expect(await screen.findByText('ไม่มีรายการ')).toBeVisible()
  expect(window.location.search).toBe('?filter=agreement_missing')
})

test('the brand page shows the status and leads to the verification', async () => {
  window.history.replaceState(null, '', `/brands/${brandId}`)
  open({ approvedNumber: 1, submissions: [waiting(), approved()], channels: [inReview()] })

  const section = within(await part('การยืนยันแบรนด์'))
  expect(await section.findByText('ผลอนุมัติใช้ได้')).toBeVisible()
  expect(section.getByText(/^ฉบับที่ 1 ตั้งแต่ 21 ธันวาคม 2569/)).toBeVisible()
  expect(section.getByText('ข้อมูลฉบับที่ 2 · ช่องทาง 1 รายการ')).toBeVisible()
  expect(section.getByRole('link', { name: 'เปิดหน้าตรวจสอบแบรนด์' })).toHaveAttribute(
    'href',
    `/brands/${brandId}/verification`,
  )
})

test('approves a changed version after showing what differs from the approved one', async () => {
  const changed = waiting({
    details: { ...details, categories: ['coffee', 'tea'] },
    documents: [file(), file({ fileId: 'file-2', type: 'premises' })],
  })
  const { server, saves, bodies, user } = open({
    approvedNumber: 1,
    submissions: [changed, approved()],
  })
  const data = within(await part('ข้อมูลที่ส่ง ฉบับที่ 2'))
  expect(data.getByText('กาแฟ · ชา')).toBeVisible()
  expect(data.getByText('ที่อนุมัติไว้: กาแฟ')).toBeVisible()
  expect(data.getAllByText('เปลี่ยน')).toHaveLength(1)
  const documents = within(await part('เอกสาร'))
  expect(documents.getByRole('row', { name: /หลักฐานที่ตั้ง/ })).toHaveTextContent('ไฟล์ใหม่')
  expect(documents.getByRole('row', { name: /หลักฐานตัวตน/ })).not.toHaveTextContent('ไฟล์ใหม่')

  await user.click(await button('บันทึกผลการตรวจสอบ'))
  expect(screen.getByRole('heading', { name: 'บันทึกผลของฉบับที่ 2' })).toHaveFocus()
  await user.click(await button('บันทึกผล'))
  expect(await screen.findByText('เลือกผลการตรวจสอบ')).toBeVisible()
  await user.click(screen.getByRole('radio', { name: /^อนุมัติ/ }))
  expect(bodies(decide)).toEqual([])
  saves(decide, {
    approvedNumber: 2,
    submissions: [
      approved({ ...changed, status: 'approved', approval: approved().approval }),
      server.data.submissions[1]!,
    ],
  })
  await user.click(await button('บันทึกผล'))

  expect(await screen.findByText('บันทึกผลของฉบับที่ 2 แล้ว: อนุมัติ')).toBeVisible()
  expect(bodies(decide)).toEqual([{ version: 4, decision: 'approved', reason: null }])
  expect(screen.queryByRole('button', { name: 'บันทึกผลการตรวจสอบ' })).not.toBeInTheDocument()
  expect(screen.getByRole('heading', { level: 1 })).toHaveFocus()
})

test('says that a version has no documents, and approves it all the same', async () => {
  const { saves, bodies, user } = open({ submissions: [waiting({ documents: [] })] })
  const documents = within(await part('เอกสาร'))
  expect(documents.getByText('ไม่มีเอกสารแนบ')).toBeVisible()
  expect(documents.queryByRole('table')).not.toBeInTheDocument()

  await user.click(await button('บันทึกผลการตรวจสอบ'))
  await user.click(screen.getByRole('radio', { name: /^อนุมัติ/ }))
  expect(screen.getByText(/ฉบับนี้ไม่มีเอกสารแนบ แต่อนุมัติได้/)).toBeVisible()
  saves(decide, {
    approvedNumber: 2,
    submissions: [approved({ id: 'submission-2', number: 2, documents: [] })],
  })
  await user.click(await button('บันทึกผล'))

  expect(await screen.findByText('บันทึกผลของฉบับที่ 2 แล้ว: อนุมัติ')).toBeVisible()
  expect(bodies(decide)).toEqual([{ version: 4, decision: 'approved', reason: null }])
})

test('says why a version cannot be approved, before and after the server refuses', async () => {
  const { api, server, user } = open({ submissions: [waiting()] })
  await user.click(await button('บันทึกผลการตรวจสอบ'))
  await user.click(screen.getByRole('radio', { name: /^อนุมัติ/ }))
  api.answer(decide, () => {
    // A new version of the agreement came out.
    server.data = {
      ...server.data,
      agreement: { currentVersion: 2, acceptedAt: null },
    }
    return Response.json(
      {
        type: 'about:blank',
        title: 'Error',
        status: 409,
        code: 'agreement_required',
        traceId: 't',
      },
      { status: 409, headers: { 'Content-Type': 'application/problem+json' } },
    )
  })
  await user.click(await button('บันทึกผล'))

  expect(await screen.findByRole('alert')).toHaveTextContent('ยังไม่ได้ยอมรับข้อตกลงฉบับปัจจุบัน')
  const choice = await screen.findByRole('radio', { name: /ยังอนุมัติไม่ได้/ })
  expect(choice).toBeDisabled()
  expect(choice).toHaveAccessibleName(/ข้อตกลงฉบับปัจจุบัน \(ฉบับที่ 2\)/)
})

test('asks for corrections with a reason, and asks first before rejecting', async () => {
  const { saves, bodies, user } = open({ submissions: [waiting()] })
  await user.click(await button('บันทึกผลการตรวจสอบ'))
  await user.click(screen.getByRole('radio', { name: /^ให้แก้ไข/ }))
  await user.type(reasonField(), 'สั้นไป')
  await user.click(await button('บันทึกผล'))
  expect(await screen.findByText('ใช้อย่างน้อย 10 ตัวอักษร')).toBeVisible()
  await user.clear(reasonField())
  await user.type(reasonField(), reason)

  await user.click(screen.getByRole('radio', { name: /^ไม่ผ่าน/ }))
  await user.click(await button('บันทึกผล'))
  await user.click(within(await screen.findByRole('alertdialog')).getByText('กลับไปแก้ไข'))
  expect(bodies(decide)).toEqual([])
  expect(reasonField()).toHaveValue(reason)

  await user.click(screen.getByRole('radio', { name: /^ให้แก้ไข/ }))
  saves(decide, {
    submissions: [waiting({ status: 'correction_required', decisionReason: reason })],
  })
  await user.click(await button('บันทึกผล'))
  expect(await screen.findByText('บันทึกผลของฉบับที่ 2 แล้ว: ให้แก้ไข')).toBeVisible()
  expect(bodies(decide)).toEqual([{ version: 4, decision: 'correction_required', reason }])
})

test('keeps what was typed when another operator decided first', async () => {
  const { api, server, user } = open({ submissions: [waiting()] })
  await user.click(await button('บันทึกผลการตรวจสอบ'))
  await user.click(screen.getByRole('radio', { name: /^ให้แก้ไข/ }))
  await user.type(reasonField(), reason)
  api.refuse(decide, 409, 'submission_decided')
  server.data = {
    ...server.data,
    approvedNumber: 2,
    submissions: [approved({ id: 'submission-2', number: 2 })],
  }
  await user.click(await button('บันทึกผล'))

  expect(await screen.findByRole('alert')).toHaveTextContent('มีผู้ดูแลคนอื่นบันทึกผล')
  expect(await screen.findByText(/^รายการนี้ไม่รอผลแล้ว/)).toBeVisible()
  expect(reasonField()).toHaveValue(reason)
  expect(await button('บันทึกผล')).toBeDisabled()

  // Leaving would lose the reason.
  await user.click(screen.getByRole('link', { name: 'ข้อมูลแบรนด์' }))
  await user.click(await button('ทิ้งการแก้ไข'))
  await waitFor(() => expect(window.location.pathname).toBe(`/brands/${brandId}`))
})

test('one form is open at a time, and the one opened instead takes focus', async () => {
  const { user } = open({ submissions: [waiting()], channels: [inReview()] })
  await user.click(await button('บันทึกผลการตรวจสอบ'))
  await user.click(screen.getByRole('radio', { name: /^ให้แก้ไข/ }))
  await user.click(await button(/^ไม่ให้ผ่าน – เว็บไซต์/))
  await user.click(await button('ทิ้งการแก้ไข'))

  await waitFor(() => expect(screen.getByRole('heading', { name: /^ไม่ให้ เว็บไซต์/ })).toHaveFocus())
  expect(screen.queryByRole('heading', { name: /^บันทึกผลของฉบับ/ })).not.toBeInTheDocument()
})

test('explains that nothing can be decided while onboarding is paused', async () => {
  const { api, user } = open({ submissions: [waiting()] })
  api.refuse(decide, 403, 'activity_unavailable')
  await user.click(await button('บันทึกผลการตรวจสอบ'))
  await user.click(screen.getByRole('radio', { name: /^อนุมัติ/ }))
  await user.click(await button('บันทึกผล'))

  expect(await screen.findByRole('alert')).toHaveTextContent('การรับแบรนด์เข้าร่วมไม่ได้เปิด')
  expect(await button('บันทึกผล')).toBeEnabled()
})

test('withdraws an approval with a reason, after a question', async () => {
  const { server, saves, bodies, user } = open({ approvedNumber: 1, submissions: [approved()] })
  await user.click(await button('ยกเลิกผลอนุมัติ'))
  await user.type(reasonField(), reason)
  await user.click(await button('ยกเลิกผลอนุมัติ'))
  expect(bodies(withdraw)).toEqual([])
  const ended = {
    status: 'withdrawn',
    endedAt: '2026-12-29T03:00:00Z',
    endedBy: 'operator-8',
    endReason: reason,
  }
  const old = server.data.submissions[0]!
  saves(withdraw, {
    approvedNumber: null,
    submissions: [{ ...old, approval: { ...old.approval!, ...ended } }],
  })
  await user.click(await button('ยืนยันยกเลิกผลอนุมัติ'))

  expect(await screen.findByText('ยกเลิกผลอนุมัติแล้ว')).toBeVisible()
  expect(bodies(withdraw)).toEqual([{ reason }])
  expect(within(await part('สถานะ')).getByText('ผลอนุมัติถูกยกเลิก')).toBeVisible()
  expect(screen.queryByRole('button', { name: 'ยกเลิกผลอนุมัติ' })).not.toBeInTheDocument()
  await waitFor(() => expect(screen.getByRole('heading', { level: 1 })).toHaveFocus())
})

test('keeps every version, with its data, reason and operator', async () => {
  const { user } = open({
    submissions: [
      waiting(),
      waiting({
        id: 'submission-1',
        number: 1,
        status: 'rejected',
        details: { ...details, legalName: 'ชื่อเดิม' },
        decidedBy: 'operator-7',
        decidedAt: '2026-12-21T03:00:00Z',
        decisionReason: reason,
      }),
    ],
  })
  const row = within(await part('ประวัติ')).getByRole('row', { name: /ฉบับที่ 1/ })
  expect(row).toHaveTextContent(reason)
  expect(row).toHaveTextContent('operator-7')

  await user.click(await button('ดูข้อมูล – ฉบับที่ 1'))
  expect(within(await part('ข้อมูลที่ส่ง ฉบับที่ 1')).getByText('ชื่อเดิม')).toBeVisible()
  expect(screen.queryByRole('button', { name: 'บันทึกผลการตรวจสอบ' })).not.toBeInTheDocument()
  expect(window.location.search).toBe('?version=1')
  await user.click(await button(/^กลับไปฉบับล่าสุด/))
  expect(await part('ข้อมูลที่ส่ง ฉบับที่ 2')).toBeVisible()
})

test('downloads a document, and explains when files cannot be opened', async () => {
  const { api, user } = open({ submissions: [waiting()] })
  const route = `GET ${one}/verification/files/file-1`
  api.refuse(route, 503, 'files_unavailable')
  await user.click(await button('ดาวน์โหลด – หลักฐานตัวตน'))
  expect(await screen.findByRole('alert')).toHaveTextContent('ตอนนี้เปิดไฟล์ไม่ได้')

  URL.createObjectURL = vi.fn(() => 'blob:file')
  URL.revokeObjectURL = vi.fn()
  const saved: string[] = []
  vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (
    this: HTMLAnchorElement,
  ) {
    saved.push(this.download)
  })
  api.answer(
    route,
    () =>
      new Response('%PDF-', {
        headers: { 'Content-Disposition': 'attachment; filename=identity-1.pdf' },
      }),
  )
  await user.click(await button('ดาวน์โหลด – หลักฐานตัวตน'))
  await waitFor(() => expect(saved).toEqual(['identity-1.pdf']))
  expect(screen.queryByRole('alert')).not.toBeInTheDocument()
})

test('puts a live channel into review with a reason, after a question', async () => {
  const { saves, bodies, user } = open({ channels: [channel()] })
  const link = await screen.findByRole('link', { name: /doi\.example\.com/ })
  expect(link).toHaveAttribute('target', '_blank')
  expect(link).toHaveAttribute('rel', 'noopener noreferrer')

  await user.click(await button(/^นำเข้าตรวจสอบ – เว็บไซต์/))
  await user.type(reasonField(), reason)
  await user.click(await button('นำเข้าตรวจสอบ'))
  expect(bodies(startReview)).toEqual([])
  saves(startReview, {
    channels: [
      inReview({
        reviewCause: 'operator',
        reviewReason: reason,
        reviewBy: 'operator-7',
        otherBrands: [],
      }),
    ],
  })
  await user.click(await button('ยืนยันนำเข้าตรวจสอบ'))

  expect(await screen.findByText(/^นำ เว็บไซต์ .* เข้าตรวจสอบแล้ว/)).toBeVisible()
  expect(bodies(startReview)).toEqual([{ version: 1, reason }])
  const row = within(await part('ช่องทาง')).getByRole('row', { name: /เว็บไซต์/ })
  expect(row).toHaveTextContent('รอการตรวจสอบ')
  expect(row).toHaveTextContent(`เหตุผล: ${reason}`)
  expect(row).toHaveTextContent('operator-7')
  await waitFor(() => expect(screen.getByRole('heading', { level: 1 })).toHaveFocus())
})

test('passes a channel after naming the other brands with its address', async () => {
  const { saves, bodies, user } = open({ channels: [inReview()] })
  expect(await screen.findByRole('link', { name: 'Slow Hill' })).toHaveAttribute(
    'href',
    '/brands/brand-9/verification',
  )
  await user.click(await button(/^ให้ผ่าน – เว็บไซต์/))
  const form = within(await screen.findByRole('form', { name: /^ให้ เว็บไซต์ .* ผ่าน$/ }))
  expect(form.getByText(/^แบรนด์อื่นใช้ที่อยู่นี้ด้วย: Slow Hill/)).toBeVisible()
  saves(decideChannel, {
    channels: [
      inReview({
        status: 'live',
        version: 3,
        decidedBy: 'operator-7',
        decidedAt: '2026-12-29T03:00:00Z',
        otherBrands: [],
      }),
    ],
  })
  await user.click(await button('บันทึกว่าผ่าน'))

  expect(await screen.findByText(/^บันทึกว่า เว็บไซต์ .* ผ่านแล้ว/)).toBeVisible()
  expect(bodies(decideChannel)).toEqual([{ version: 2, decision: 'passed', reason: null }])
  expect(within(await part('ช่องทาง')).getByText('ใช้งานได้')).toBeVisible()
  expect(await button(/^นำเข้าตรวจสอบ – เว็บไซต์/)).toBeVisible()
})

test('refuses a channel with a reason, which stays when another operator decided first', async () => {
  const { api, server, saves, bodies, user } = open({ channels: [inReview()] })
  await user.click(await button(/^ไม่ให้ผ่าน – เว็บไซต์/))
  await user.type(reasonField(), reason)
  await user.click(await button('บันทึกว่าไม่ผ่าน'))
  api.refuse(decideChannel, 409, 'channel_changed')
  // The other operator passed it, and someone put it into review again.
  server.data = { ...server.data, channels: [inReview({ version: 4 })] }
  await user.click(await button('ยืนยันบันทึกว่าไม่ผ่าน'))
  expect(await screen.findByRole('alert')).toHaveTextContent('ช่องทางนี้เปลี่ยนไปแล้ว')
  expect(reasonField()).toHaveValue(reason)
  expect(await button('บันทึกว่าไม่ผ่าน')).toBeDisabled()

  await user.click(await button('ยกเลิก'))
  await user.click(await button('ทิ้งการแก้ไข'))
  await user.click(await button(/^ไม่ให้ผ่าน – เว็บไซต์/))
  await user.type(reasonField(), reason)
  await user.click(await button('บันทึกว่าไม่ผ่าน'))
  saves(decideChannel, {
    channels: [
      inReview({
        status: 'refused',
        version: 5,
        decidedBy: 'operator-8',
        decidedAt: '2026-12-29T03:00:00Z',
        decisionReason: reason,
        otherBrands: [],
      }),
    ],
  })
  await user.click(await button('ยืนยันบันทึกว่าไม่ผ่าน'))

  expect(await screen.findByText(/^บันทึกว่า เว็บไซต์ .* ไม่ผ่านแล้ว$/)).toBeVisible()
  expect(bodies(decideChannel).at(-1)).toEqual({ version: 4, decision: 'refused', reason })
  const row = within(await part('ช่องทาง')).getByRole('row', { name: /เว็บไซต์/ })
  expect(row).toHaveTextContent('ไม่ผ่านการตรวจสอบ')
  expect(row).toHaveTextContent(reason)
})

test('the preview shows public facts, and a badge that promises no more than was checked', async () => {
  const { server } = open()
  server.facts = {
    publicName: 'ดอยทดสอบ',
    legalName: 'บริษัท ดอยทดสอบ จำกัด',
    categories: ['coffee'],
    roles: ['maker'],
    district: 'เมือง',
    province: 'เชียงใหม่',
    address: null,
    publicEmail: null,
    publicPhone: null,
    checkedAt: '2026-12-21T03:00:00Z',
    channels: [
      {
        id: '01a2c688-7d9d-7c4f-9f54-d10e88bea421',
        type: 'website',
        address: 'https://doi.example.com/',
      },
    ],
  }
  const preview = within(await part('ตัวอย่างข้อมูลสาธารณะ'))
  expect(await preview.findByText('ตรวจทานข้อมูลแบรนด์เมื่อ 21 ธ.ค. 2569')).toBeVisible()
  expect(preview.getByText(/ไม่ได้ยืนยันตัวตนหรือที่ตั้งของผู้ขาย/)).toHaveTextContent(
    'ไม่ใช่การรับประกันคุณภาพสินค้า การคืนเงิน',
  )
  expect(preview.getByText('เมือง เชียงใหม่')).toBeVisible()
  expect(preview.getByText('เว็บไซต์: https://doi.example.com/')).toBeVisible()
})

test('without an approval the preview shows no facts and no badge', async () => {
  open()
  const preview = within(await part('ตัวอย่างข้อมูลสาธารณะ'))
  expect(await preview.findByText(/^ยังไม่มีข้อมูลสาธารณะ/)).toBeVisible()
  expect(preview.queryByText(/ตรวจทานข้อมูลแบรนด์/)).not.toBeInTheDocument()
})
