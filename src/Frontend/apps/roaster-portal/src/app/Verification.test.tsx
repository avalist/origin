import type { components } from '@origin/api-client'
import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, expect, test, vi } from 'vitest'
import { App } from './App'
import { access, fakeApi } from './fake-api'

type Schemas = components['schemas']
type Verification = Schemas['VerificationResponse']
type Submission = Schemas['SubmissionResponse']

const base = '/api/v1/brand/verification'
const read = `GET ${base}`
const saveDetails = `PUT ${base}/draft`
const saveDocuments = `PUT ${base}/draft/documents`
const submit = `POST ${base}/draft/submit`
const upload = `POST ${base}/draft/files?type=identity`
const accept = 'POST /api/v1/brand/agreement/accept'

const agreement: Schemas['AgreementResponse'] = {
  version: 1,
  date: '2026-12-01',
  fingerprint: 'print-1',
  isPlaceholder: true,
  text: 'ข้อความข้อตกลงฉบับเต็ม',
  acceptedAt: null,
}

const draft = (values: Partial<Submission> = {}): Submission => ({
  number: 1,
  status: 'draft',
  version: 3,
  details: {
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
  },
  documents: [],
  contentRightsConfirmed: false,
  submittedAt: null,
  ...values,
})

const evidence = (values: Partial<Schemas['DocumentResponse']> = {}) => ({
  fileId: 'file-1',
  type: 'identity',
  state: 'stored',
  contentType: 'application/pdf',
  size: 2048,
  addedAt: '2026-12-28T03:00:00Z',
  ...values,
})

beforeEach(() => window.history.replaceState(null, '', '/verification'))

/** The verification page of an owner. Set `server.data` to change what the server says next. */
function open(values: Partial<Verification> = {}) {
  const api = fakeApi('active')
  const server: {
    data: Verification
    agreement: typeof agreement
    facts: Schemas['PublicBrandFacts'] | null
  } = {
    data: {
      approval: null,
      inProgress: null,
      latestDecision: null,
      checklist: {
        version: 2,
        items: [
          { type: 'identity', rule: 'optional' },
          { type: 'premises', rule: 'optional' },
          { type: 'food_permit', rule: 'optional' },
          { type: 'content_rights', rule: 'confirmation' },
        ],
      },
      ...values,
    },
    agreement,
    facts: null,
  }
  api.answer('GET /api/v1/brand/access', () => access('owner'))
  api.answer(read, () => server.data)
  api.answer('GET /api/v1/brand/agreement', () => server.agreement)
  api.answer(`GET ${base}/public-preview`, () => ({ facts: server.facts }))
  render(<App />)
  return { api, server, user: userEvent.setup() }
}

const button = (name: string) => screen.findByRole('button', { name })
const part = (name: string) => screen.findByRole('region', { name })
const noContent = () => new Response(null, { status: 204 })

test('accepts the agreement that was shown, only after ticking the box', async () => {
  const { api, server, user } = open()
  expect(await screen.findByText('ข้อความข้อตกลงฉบับเต็ม')).toBeVisible()
  const box = screen.getByRole('checkbox', { name: /ยอมรับในนามของแบรนด์/ })
  expect(box).not.toBeChecked()
  expect(await button('ยอมรับข้อตกลง')).toBeDisabled()
  api.respond(accept, () => {
    server.agreement = { ...agreement, acceptedAt: '2026-12-29T03:00:00Z' }
    return noContent()
  })

  await user.click(box)
  await user.click(await button('ยอมรับข้อตกลง'))

  expect(await screen.findByText('ยอมรับข้อตกลงแล้ว')).toBeVisible()
  expect(api.bodies(accept)).toEqual([{ version: 1, fingerprint: 'print-1' }])
  expect(screen.getByRole('heading', { level: 1 })).toHaveFocus()
})

test('shows a new version of the agreement with an empty box', async () => {
  const { api, server, user } = open()
  await user.click(await screen.findByRole('checkbox', { name: /ยอมรับในนามของแบรนด์/ }))
  server.agreement = { ...agreement, version: 2, fingerprint: 'print-2', text: 'ฉบับใหม่' }
  api.refuse(accept, 409, 'agreement_changed')
  await user.click(await button('ยอมรับข้อตกลง'))

  expect(await screen.findByText('ฉบับใหม่')).toBeVisible()
  expect(screen.getByRole('checkbox', { name: /ฉบับที่ 2/ })).not.toBeChecked()
})

test('shows why a version needs correction and starts the next one from it', async () => {
  const { api, server, user } = open({
    latestDecision: {
      number: 1,
      status: 'correction_required',
      reason: 'ที่อยู่ไม่ตรงกับเอกสาร',
      decidedAt: '2026-12-28T03:00:00Z',
    },
  })
  const status = await part('สถานะ')
  expect(status).toHaveTextContent('ต้องแก้ไข')
  expect(status).toHaveTextContent('ที่อยู่ไม่ตรงกับเอกสาร')
  api.refuse(`POST ${base}/draft`, 403, 'activity_unavailable')
  await user.click(await button('เริ่มฉบับใหม่จากข้อมูลเดิม'))
  expect(await screen.findByRole('alert')).toHaveTextContent('ข้อมูลที่บันทึกแล้วยังอยู่')

  api.respond(`POST ${base}/draft`, () => {
    server.data = { ...server.data, inProgress: draft({ number: 2 }) }
    return noContent()
  })
  await user.click(await button('เริ่มฉบับใหม่จากข้อมูลเดิม'))

  expect(await part('ธุรกิจ')).toHaveTextContent('บริษัท ดอยทดสอบ จำกัด')
  expect(await part('สถานะ')).toHaveTextContent('ที่อยู่ไม่ตรงกับเอกสาร')
})

test('saves one part, checks it first and never sends a number for a person', async () => {
  const { api, user } = open({ inProgress: draft() })
  api.succeed(saveDetails)
  await user.click(await button('แก้ไข – ธุรกิจ'))
  expect(screen.getByLabelText('ประเภทผู้ขาย')).toHaveFocus()
  const number = screen.getByLabelText('เลขทะเบียนนิติบุคคล')
  await user.clear(number)
  await user.type(number, '123')
  await user.click(await button('บันทึก'))
  expect(await screen.findByText('กรอกตัวเลข 13 หลัก')).toBeVisible()
  await user.clear(number)
  await user.type(number, '0105500000001')

  await user.selectOptions(screen.getByLabelText('ประเภทผู้ขาย'), 'person')
  expect(screen.queryByLabelText('เลขทะเบียนนิติบุคคล')).not.toBeInTheDocument()
  await user.click(await button('บันทึก'))

  expect(await screen.findByText('บันทึกธุรกิจแล้ว')).toBeVisible()
  expect(api.bodies(saveDetails)).toEqual([
    {
      version: 3,
      details: expect.objectContaining({
        sellerType: 'person',
        registrationNumber: null,
        addressLine: '1 ถนนทดสอบ',
      }) as unknown,
    },
  ])
})

test('a half-typed company number does not stop a person from saving', async () => {
  const { api, user } = open({ inProgress: draft() })
  api.succeed(saveDetails)
  await user.click(await button('แก้ไข – ธุรกิจ'))
  const number = screen.getByLabelText('เลขทะเบียนนิติบุคคล')
  await user.clear(number)
  await user.type(number, '123')
  await user.selectOptions(screen.getByLabelText('ประเภทผู้ขาย'), 'person')
  await user.click(await button('บันทึก'))

  expect(await screen.findByText('บันทึกธุรกิจแล้ว')).toBeVisible()
  expect(api.bodies(saveDetails)).toMatchObject([
    { details: { sellerType: 'person', registrationNumber: null } },
  ])
})

test('keeps what was typed when the draft was changed elsewhere', async () => {
  const { api, server, user } = open({ inProgress: draft() })
  await user.click(await button('แก้ไข – ธุรกิจ'))
  const name = screen.getByLabelText('ชื่อที่ผู้บริโภคเห็น')
  await user.clear(name)
  await user.type(name, 'ชื่อของฉัน')
  const newer = draft({ version: 4 })
  newer.details = { ...newer.details, publicName: 'ชื่อจากแท็บอื่น', province: 'ลำปาง' }
  server.data = { ...server.data, inProgress: newer }
  api.refuse(saveDetails, 409, 'submission_changed')
  await user.click(await button('บันทึก'))

  expect(await screen.findByText(/ชื่อที่ผู้บริโภคเห็น: ชื่อจากแท็บอื่น/)).toBeVisible()
  expect(name).toHaveValue('ชื่อของฉัน')
  api.succeed(saveDetails)
  await user.click(await button('บันทึก'))

  expect(await screen.findByText('บันทึกธุรกิจแล้ว')).toBeVisible()
  expect(api.bodies(saveDetails)[1]).toMatchObject({
    version: 4,
    details: { publicName: 'ชื่อของฉัน', province: 'ลำปาง' },
  })
})

test('asks before unsaved text is lost by leaving the page', async () => {
  const { user } = open({ inProgress: draft() })
  await user.click(await button('แก้ไข – ที่ตั้งและการติดต่อ'))
  await user.type(screen.getByLabelText('ที่อยู่'), ' ชั้น 2')
  await user.click(screen.getByRole('link', { name: 'หน้าแรก' }))
  await user.click(await button('กลับไปแก้ไขต่อ'))
  expect(screen.getByLabelText('ที่อยู่')).toHaveValue('1 ถนนทดสอบ ชั้น 2')

  await user.click(screen.getByRole('link', { name: 'หน้าแรก' }))
  await user.click(await button('ทิ้งการแก้ไข'))

  const summary = await part('ยืนยันแบรนด์')
  expect(await within(summary).findByText('แบบร่าง')).toBeVisible()
})

test('uploads a file, and refuses one that is empty or too large without sending it', async () => {
  const { api, server, user } = open({ inProgress: draft() })
  const input = await screen.findByLabelText('เลือกไฟล์ – หลักฐานตัวตน')
  expect(await part('เอกสาร')).toHaveTextContent('ปิดศาสนาและหมู่เลือด')
  await user.upload(input, new File([], 'empty.pdf', { type: 'application/pdf' }))
  expect(await screen.findByRole('alert')).toHaveTextContent('ไฟล์นี้ว่างเปล่า')
  const large = new File(['x'], 'large.pdf', { type: 'application/pdf' })
  Object.defineProperty(large, 'size', { value: 10 * 1024 * 1024 + 1 })
  await user.upload(input, large)
  expect(await screen.findByRole('alert')).toHaveTextContent('ใหญ่เกิน 10 MB')
  expect(api.calls(upload)).toHaveLength(0)

  let finish: (answer: Response) => void = () => {}
  api.respond(upload, () => new Promise<Response>((resolve) => (finish = resolve)))
  const file = new File(['%PDF-'], 'id.pdf', { type: 'application/pdf' })
  await user.upload(input, file)
  expect(await screen.findByText(/กำลังอัปโหลด id.pdf/)).toBeVisible()
  await waitFor(() => expect(api.bodies(upload)).toEqual([file]))
  server.data = { ...server.data, inProgress: draft({ documents: [evidence()] }) }
  finish(Response.json({ id: 'file-1' }))

  const files = await screen.findByRole('list', { name: 'ไฟล์ของหลักฐานตัวตน' })
  expect(files).toHaveTextContent('PDF 2 KB')
  expect(screen.queryByRole('alert')).not.toBeInTheDocument()
})

test('the documents form waits for an upload, so that its result is seen', async () => {
  const { api, user } = open({ inProgress: draft() })
  let finish: (answer: Response) => void = () => {}
  api.respond(upload, () => new Promise<Response>((resolve) => (finish = resolve)))
  await user.upload(
    await screen.findByLabelText('เลือกไฟล์ – หลักฐานตัวตน'),
    new File(['x'], 'id.pdf', { type: 'application/pdf' }),
  )
  await screen.findByText(/กำลังอัปโหลด id.pdf/)
  expect(await button('แก้ไขคำยืนยันสิทธิ์ – เอกสาร')).toBeDisabled()
  await waitFor(() => expect(api.calls(upload)).toHaveLength(1))
  finish(
    Response.json(
      { type: 'about:blank', title: 'Error', status: 400, code: 'file_type_invalid', traceId: 't' },
      { status: 400, headers: { 'Content-Type': 'application/problem+json' } },
    ),
  )

  expect(await screen.findByRole('alert')).toHaveTextContent('ไฟล์นี้ใช้ไม่ได้')
  expect(await button('แก้ไขคำยืนยันสิทธิ์ – เอกสาร')).toBeEnabled()
})

test('shows a file whose upload failed, and removes it after a question', async () => {
  const { api, server, user } = open({ inProgress: draft() })
  const input = await screen.findByLabelText('เลือกไฟล์ – หลักฐานตัวตน')
  api.refuse(upload, 503, 'files_unavailable')
  server.data = {
    ...server.data,
    inProgress: draft({ documents: [evidence({ state: 'uploading' })] }),
  }
  await user.upload(input, new File(['%PDF-'], 'id.pdf', { type: 'application/pdf' }))
  expect(await screen.findByRole('alert')).toHaveTextContent('ตอนนี้ใช้งานไฟล์ไม่ได้')
  expect(await screen.findByText(/ยังอัปโหลดไม่เสร็จ/)).toBeVisible()

  const remove = `DELETE ${base}/draft/files/file-1`
  api.respond(remove, () => {
    server.data = { ...server.data, inProgress: draft() }
    return noContent()
  })
  await user.click(await button('นำออก – หลักฐานตัวตน ไฟล์ที่ 1'))
  expect(api.calls(remove)).toHaveLength(0)
  await user.click(await button('ยืนยันนำไฟล์ออก'))

  expect(await screen.findByText('นำไฟล์ออกจากหลักฐานตัวตนแล้ว')).toBeVisible()
  await waitFor(() =>
    expect(screen.queryByRole('list', { name: 'ไฟล์ของหลักฐานตัวตน' })).not.toBeInTheDocument(),
  )
})

test('submits without a document once the content rights are confirmed', async () => {
  const { api, server, user } = open({ inProgress: draft() })
  const documents = await part('เอกสาร')
  expect(documents).toHaveTextContent('เอกสารทุกรายการจะแนบหรือไม่ก็ได้')
  expect(documents).toHaveTextContent('ยังไม่ได้ยืนยันสิทธิ์')
  await user.click(await button('แก้ไขคำยืนยันสิทธิ์ – เอกสาร'))
  const box = screen.getByRole('checkbox', { name: /มีสิทธิ์ใช้ชื่อ โลโก้ และภาพ/ })
  expect(box).toHaveFocus()
  await user.click(box)
  server.data = { ...server.data, inProgress: draft({ version: 4 }) }
  api.refuse(saveDocuments, 409, 'submission_changed')
  await user.click(await button('บันทึก'))
  expect(await screen.findByRole('alert')).toHaveTextContent('สิ่งที่กรอกไว้ยังอยู่')
  expect(box).toBeChecked()

  api.respond(saveDocuments, () => {
    server.data = {
      ...server.data,
      inProgress: draft({ version: 5, contentRightsConfirmed: true }),
    }
    return noContent()
  })
  await user.click(await button('บันทึก'))
  expect(await screen.findByText('บันทึกคำยืนยันสิทธิ์แล้ว')).toBeVisible()
  expect(api.bodies(saveDocuments)[1]).toEqual({ version: 4, contentRightsConfirmed: true })
  expect(await part('เอกสาร')).not.toHaveTextContent('ยังไม่ได้')

  api.succeed(submit)
  await user.click(await button('ส่งให้ตรวจสอบ'))
  await user.click(await button('ยืนยันส่ง'))
  expect(await screen.findByText('ส่งข้อมูลให้ตรวจสอบแล้ว')).toBeVisible()
  expect(api.bodies(submit)).toEqual([{ version: 5 }])
})

test('shows since when the brand is approved, and no end', async () => {
  const { user } = open({
    approval: {
      number: 1,
      status: 'valid',
      categories: ['coffee'],
      roles: ['maker'],
      startedAt: '2026-12-29T03:00:00Z',
      endedAt: null,
      endReason: null,
    },
  })
  const status = await part('สถานะ')
  expect(status).toHaveTextContent('ฉบับที่ 1 ตั้งแต่ 29 ธ.ค. 2569')
  expect(status).not.toHaveTextContent('ใช้ได้ถึง')

  await user.click(screen.getByRole('link', { name: 'หน้าแรก' }))
  const summary = await part('ยืนยันแบรนด์')
  expect(await within(summary).findByText(/อนุมัติตั้งแต่ 29 ธ.ค. 2569/)).toBeVisible()
  expect(summary).not.toHaveTextContent('ใช้ได้ถึง')
})

test('downloads a file, also from a version that waits for review', async () => {
  const { api, user } = open({
    inProgress: draft({
      status: 'submitted',
      submittedAt: '2026-12-29T03:00:00Z',
      documents: [evidence()],
    }),
  })
  const createObjectURL = vi.fn(() => 'blob:test')
  vi.stubGlobal('URL', Object.assign(URL, { createObjectURL, revokeObjectURL: vi.fn() }))
  // jsdom cannot follow the link that starts a download.
  const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {})
  api.respond(`GET ${base}/files/file-1`, () => new Response('%PDF-'))

  await user.click(await button('ดาวน์โหลด – หลักฐานตัวตน ไฟล์ที่ 1'))

  await waitFor(() => expect(click).toHaveBeenCalledOnce())
  expect(createObjectURL).toHaveBeenCalledOnce()
  click.mockRestore()
  expect(await part('สถานะ')).toHaveTextContent('รอการตรวจสอบ')
  expect(screen.queryByRole('button', { name: 'แก้ไข – ธุรกิจ' })).not.toBeInTheDocument()
  expect(screen.queryByRole('button', { name: /^นำออก/ })).not.toBeInTheDocument()
})

test('submits after a question, and names every part that is missing', async () => {
  const { api, server, user } = open({ inProgress: draft() })
  api.refuse(submit, 400, 'submission_incomplete', {
    'details.postalCode': [{ code: 'required' }],
    'documents.content_rights': [{ code: 'confirmation_required' }],
  })
  await user.click(await button('ส่งให้ตรวจสอบ'))
  expect(api.calls(submit)).toHaveLength(0)
  await user.click(await button('ยืนยันส่ง'))
  const missing = await screen.findByRole('list', { name: 'สิ่งที่ต้องแก้ไข' })
  expect(within(missing).getByRole('link', { name: 'รหัสไปรษณีย์: ยังไม่ได้กรอก' })).toHaveAttribute(
    'href',
    '#premises',
  )
  expect(within(missing).getByRole('link', { name: 'สิทธิ์ในเนื้อหา: ยังไม่ได้ยืนยันสิทธิ์' })).toHaveAttribute(
    'href',
    '#documents',
  )
  await waitFor(() => expect(screen.getByRole('heading', { name: 'ตรวจสอบและส่ง' })).toHaveFocus())

  api.respond(submit, () => {
    server.data = {
      ...server.data,
      inProgress: draft({ status: 'submitted', submittedAt: '2026-12-29T03:00:00Z' }),
    }
    return noContent()
  })
  await user.click(await button('ส่งให้ตรวจสอบ'))
  await user.click(await button('ยืนยันส่ง'))

  expect(await screen.findByText('ส่งข้อมูลให้ตรวจสอบแล้ว')).toBeVisible()
  expect(api.bodies(submit)).toEqual([{ version: 3 }, { version: 3 }])
  await waitFor(() => expect(screen.getByRole('heading', { level: 1 })).toHaveFocus())
  expect(screen.queryByRole('button', { name: 'ส่งให้ตรวจสอบ' })).not.toBeInTheDocument()
})

test('previews only public facts, and says what the badge does not promise', async () => {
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
    checkedAt: '2026-12-29T03:00:00Z',
    channels: [
      {
        id: '01a2c688-7d9d-7c4f-9f54-d10e88bea421',
        type: 'website',
        address: 'https://doi.example.com/',
      },
    ],
  }

  expect(await screen.findByText('ตรวจทานข้อมูลแบรนด์เมื่อ 29 ธ.ค. 2569')).toBeVisible()
  const preview = await part('ตัวอย่างข้อมูลสาธารณะ')
  expect(preview).toHaveTextContent('ไม่ใช่การรับประกันคุณภาพสินค้า การคืนเงิน')
  expect(preview).toHaveTextContent('https://doi.example.com/')
  expect(preview).toHaveTextContent('ไม่ได้ยืนยันตัวตนหรือที่ตั้งของผู้ขาย')
})

test('shows what the server answers when the page is not for this person', async () => {
  const { api } = open()
  api.refuse(read, 403, 'permission_denied')

  expect(await screen.findByRole('alert')).toHaveTextContent('ไม่มีสิทธิ์')
  expect(screen.queryByRole('region', { name: 'สถานะ' })).not.toBeInTheDocument()
})
