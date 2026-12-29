import type { components } from '@origin/api-client'
import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, expect, test } from 'vitest'
import { App } from './App'
import { fakeApi } from './fake-api'

type Term = components['schemas']['TaxonomyTermResponse']

const base = '/api/v1/admin/taxonomy'
const list = (category: string, field: string) =>
  `GET ${base}?${new URLSearchParams({ category, field })}`
const origins = list('coffee', 'origin')
const change = `PUT ${base}/term-1`

const term = (values: Partial<Term> = {}): Term => ({
  id: 'term-1',
  category: 'coffee',
  field: 'origin',
  code: 'chiang_rai',
  label: 'เชียงราย',
  requiresGrind: false,
  retired: false,
  version: 1,
  ...values,
})
const nan = term({ id: 'term-2', code: 'nan', label: 'น่าน' })

beforeEach(() => window.history.replaceState(null, '', '/taxonomy/coffee/origin'))

/** The origins of coffee. Set `server.terms` to change what the server says next. */
function open() {
  const api = fakeApi('active')
  const server = { terms: [term(), nan] }
  api.answer(origins, () => Response.json(server.terms))
  const saves = (route: string, saved: Term, status = 200) =>
    api.answer(route, () => {
      server.terms = [...server.terms.filter(({ id }) => id !== saved.id), saved]
      return Response.json(saved, { status })
    })
  const bodies = (route: string) => api.calls(route).map(({ body }) => body)
  render(<App />)
  return { api, server, saves, bodies, user: userEvent.setup() }
}

const button = (name: string) => screen.findByRole('button', { name })
const label = () => screen.getByLabelText('ชื่อที่แสดง')
const row = (name: RegExp) => screen.findByRole('row', { name })

test('the menu leads to the terms of each category, and fixed lists cannot be added to', async () => {
  window.history.replaceState(null, '', '/')
  const { api, user } = open()
  api.answer(list('tea', 'origin'), () => Response.json([]))
  api.answer(list('tea', 'format'), () =>
    Response.json([term({ category: 'tea', field: 'format', code: 'tea_bag', label: 'ถุงชา' })]),
  )
  await user.click(await screen.findByRole('link', { name: 'คำที่ใช้กับสินค้า' }))
  expect(await screen.findByRole('table', { name: 'แหล่งปลูกของกาแฟ' })).toHaveTextContent('เชียงราย')
  expect(screen.getByRole('heading', { level: 1 })).toHaveFocus()

  await user.selectOptions(screen.getByLabelText('หมวดสินค้า'), 'ชา')
  expect(await screen.findByText('ยังไม่มีคำในรายการนี้')).toBeVisible()
  await user.selectOptions(screen.getByLabelText('รายการคำ'), 'รูปแบบสินค้า')
  expect(await screen.findByRole('table', { name: 'รูปแบบสินค้าของชา' })).toHaveTextContent('ถุงชา')
  expect(window.location.pathname).toBe('/taxonomy/tea/format')
  expect(screen.queryByRole('button', { name: 'เพิ่มคำ' })).not.toBeInTheDocument()
  expect(await button('แก้ไข – ถุงชา')).toBeVisible()
})

test('adds a term, after a code that is not valid or already used is pointed out', async () => {
  const { api, saves, bodies, user } = open()
  await user.click(await button('เพิ่มคำ'))
  expect(label()).toHaveFocus()
  await user.type(label(), 'เชียงใหม่')
  const code = screen.getByLabelText(/^รหัส/)
  await user.type(code, 'Chiang Mai')
  await user.click(await button('เพิ่มคำ'))
  expect(await screen.findByText(/^ใช้ a-z ตัวเล็ก/)).toBeVisible()
  expect(bodies(`POST ${base}`)).toEqual([])

  api.refuse(`POST ${base}`, 409, 'taxonomy_code_used')
  await user.clear(code)
  await user.type(code, 'nan')
  await user.click(await button('เพิ่มคำ'))
  expect(await screen.findByText(/^รหัสนี้ถูกใช้ในรายการนี้แล้ว/)).toBeVisible()
  await waitFor(() => expect(code).toHaveFocus())
  expect(label()).toHaveValue('เชียงใหม่')

  saves(`POST ${base}`, term({ id: 'term-3', code: 'chiang_mai', label: 'เชียงใหม่' }), 201)
  await user.clear(code)
  await user.type(code, 'chiang_mai')
  await user.click(await button('เพิ่มคำ'))
  expect(await screen.findByText('เพิ่ม เชียงใหม่ แล้ว')).toBeVisible()
  expect(await row(/chiang_mai/)).toHaveTextContent('ใช้อยู่')
  expect(bodies(`POST ${base}`)[1]).toEqual({
    category: 'coffee',
    field: 'origin',
    code: 'chiang_mai',
    label: 'เชียงใหม่',
  })
})

test('corrects a label and retires the term, which stays in the list', async () => {
  const { saves, bodies, user } = open()
  saves(change, term({ label: 'จังหวัดเชียงราย', retired: true, version: 2 }))
  await user.click(await button('แก้ไข – เชียงราย'))
  await user.clear(label())
  await user.type(label(), 'จังหวัดเชียงราย')
  await user.click(screen.getByRole('checkbox', { name: 'เลิกใช้คำนี้' }))
  await user.click(await button('บันทึก'))

  expect(await screen.findByText('บันทึก จังหวัดเชียงราย แล้ว')).toBeVisible()
  expect(await row(/chiang_rai/)).toHaveTextContent('เลิกใช้แล้ว')
  expect(bodies(change)).toEqual([{ label: 'จังหวัดเชียงราย', retired: true, version: 1 }])
  expect(screen.queryByLabelText('ชื่อที่แสดง')).not.toBeInTheDocument()
})

test('a stale change keeps what was typed until the operator agrees to load the newer one', async () => {
  const { api, server, saves, bodies, user } = open()
  api.refuse(change, 409, 'taxonomy_term_changed')
  await user.click(await button('แก้ไข – เชียงราย'))
  await user.type(label(), ' 2')
  server.terms = [term({ label: 'เชียงรายใหม่', version: 2 }), nan]
  await user.click(await button('บันทึก'))

  expect(await screen.findByRole('alert')).toHaveTextContent('คำนี้ถูกเปลี่ยนไปแล้ว')
  expect(await screen.findByText(/^ค่าล่าสุดในระบบ/)).toHaveTextContent('เชียงรายใหม่ (ใช้อยู่)')
  expect(label()).toHaveValue('เชียงราย 2')
  await user.click(await button('โหลดค่าล่าสุด'))
  await user.click(await button('กลับไปแก้ไขต่อ'))
  expect(label()).toHaveValue('เชียงราย 2')

  await user.click(await button('โหลดค่าล่าสุด'))
  await user.click(await button('แทนที่ด้วยค่าล่าสุด'))
  expect(label()).toHaveValue('เชียงรายใหม่')
  expect(screen.queryByRole('alert')).not.toBeInTheDocument()

  saves(change, term({ label: 'เชียงรายใหม่ 2', version: 3 }))
  await user.type(label(), ' 2')
  await user.click(await button('บันทึก'))
  expect(await screen.findByText('บันทึก เชียงรายใหม่ 2 แล้ว')).toBeVisible()
  expect(bodies(change)).toEqual([
    { label: 'เชียงราย 2', retired: false, version: 1 },
    { label: 'เชียงรายใหม่ 2', retired: false, version: 2 },
  ])
})

test('asks before another list or term replaces something unsaved', async () => {
  const { api, user } = open()
  api.answer(list('coffee', 'roast'), () => Response.json([]))
  await user.click(await button('แก้ไข – เชียงราย'))
  await user.type(label(), ' 2')

  await user.click(await button('แก้ไข – น่าน'))
  await user.click(await button('กลับไปแก้ไขต่อ'))
  await user.selectOptions(screen.getByLabelText('รายการคำ'), 'ระดับการคั่ว')
  await user.click(await button('กลับไปแก้ไขต่อ'))
  expect(label()).toHaveValue('เชียงราย 2')
  expect(screen.getByLabelText('รายการคำ')).toHaveValue('origin')

  await user.selectOptions(screen.getByLabelText('รายการคำ'), 'ระดับการคั่ว')
  await user.click(await button('ทิ้งการแก้ไข'))
  expect(await screen.findByText('ยังไม่มีคำในรายการนี้')).toBeVisible()
  await waitFor(() => expect(screen.getByRole('heading', { level: 1 })).toHaveFocus())
  expect(screen.queryByLabelText('ชื่อที่แสดง')).not.toBeInTheDocument()
})

test('hides the terms from an operator who loses the permission', async () => {
  const { api, user } = open()
  const roasts = list('coffee', 'roast')
  api.answer(roasts, () => Response.json([term({ field: 'roast', code: 'dark', label: 'คั่วเข้ม' })]))
  await user.selectOptions(await screen.findByLabelText('รายการคำ'), 'ระดับการคั่ว')
  expect(await row(/คั่วเข้ม/)).toBeVisible()
  await user.selectOptions(screen.getByLabelText('รายการคำ'), 'แหล่งปลูก')

  await user.click(await button('แก้ไข – เชียงราย'))
  api.refuse(change, 403, 'permission_denied')
  api.refuse(origins, 403, 'permission_denied')
  await user.click(await button('บันทึก'))

  expect(await screen.findByRole('alert')).toHaveTextContent('บัญชีนี้ไม่มีสิทธิ์ทำรายการนี้')
  await waitFor(() => expect(screen.queryByRole('table')).not.toBeInTheDocument())
  expect(screen.queryByLabelText('ชื่อที่แสดง')).not.toBeInTheDocument()
  expect(within(screen.getByRole('main')).queryByText('เชียงราย')).not.toBeInTheDocument()

  // A list that was read earlier is gone too, even while the server has yet to answer.
  api.answer(roasts, () => new Promise<Response>(() => {}))
  await user.selectOptions(screen.getByLabelText('รายการคำ'), 'ระดับการคั่ว')
  expect(await screen.findByText('กำลังโหลดคำ')).toBeVisible()
  expect(screen.queryByText('คั่วเข้ม')).not.toBeInTheDocument()
})

test('says that terms are held during recovery', async () => {
  const { api } = open()
  api.refuse(origins, 403, 'recovery_hold')
  expect(await screen.findByRole('alert')).toHaveTextContent('ช่วงกู้คืนระบบ')
})
