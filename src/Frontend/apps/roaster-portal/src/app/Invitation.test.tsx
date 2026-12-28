import { focusManager } from '@tanstack/react-query'
import { act, render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, test } from 'vitest'
import { App } from './App'
import { access, email, fakeApi } from './fake-api'

const open = 'POST /api/v1/brand/invitations/open'
const accept = 'POST /api/v1/brand/invitations/accept'
const invitation =
  (nextStep: string, address = email) =>
  () => ({
    brandName: 'ดอยทดสอบ',
    role: 'owner',
    email: address,
    expiresAt: '2027-01-04T00:00:00Z',
    nextStep,
  })

beforeEach(() => window.history.replaceState(null, '', '/invitation#link-token'))
afterEach(() => focusManager.setFocused(undefined))

const heading = (name: string) => screen.findByRole('heading', { level: 1, name })
const button = (name: string) => screen.findByRole('button', { name })

test('a new owner sets up an account from the link, accepts and reaches the brand', async () => {
  const api = fakeApi()
  api.answer(open, invitation('set_up'))
  api.succeed(accept)
  const user = userEvent.setup()
  render(<App />)

  expect(await screen.findByText('ดอยทดสอบ')).toBeVisible()
  expect(screen.getByText(email)).toBeVisible()
  // The token is not left in the address bar or the history.
  expect(window.location.hash).toBe('')

  await user.click(await button('ตั้งค่าบัญชี'))
  await user.type(await screen.findByLabelText('รหัส 6 หลักจากแอป'), '123456')
  await user.type(screen.getByLabelText(/^รหัสผ่านใหม่/), 'correct horse battery')
  await user.type(screen.getByLabelText('ยืนยันรหัสผ่านใหม่'), 'correct horse battery{Enter}')
  await user.click(await screen.findByRole('checkbox', { name: 'ฉันบันทึกรหัสกู้คืนแล้ว' }))
  await user.click(await button('ไปต่อ'))

  api.answer('GET /api/v1/brand/access', () => access('owner'))
  await user.click(await button('ตอบรับคำเชิญ'))

  expect(await screen.findByRole('link', { name: 'จัดการทีมงาน' })).toBeVisible()
  expect(screen.getByRole('heading', { name: 'ดอยทดสอบ' })).toBeVisible()
  expect(api.bodies(accept)).toEqual([{ token: 'link-token' }])
  expect([localStorage.length, sessionStorage.length]).toEqual([0, 0])
})

test('an existing account signs in and accepts', async () => {
  const api = fakeApi()
  api.answer(open, invitation('sign_in'))
  api.succeed(accept)
  const user = userEvent.setup()
  render(<App />)

  expect(await screen.findByText('ดอยทดสอบ')).toBeVisible()
  await user.type(screen.getByLabelText('อีเมล'), email)
  await user.type(screen.getByLabelText('รหัสผ่าน'), 'correct horse battery{Enter}')
  await user.type(await screen.findByLabelText(/รหัส 6 หลัก/), '123456{Enter}')
  await user.click(await button('ตอบรับคำเชิญ'))

  expect(await heading('พอร์ทัลแบรนด์')).toBeVisible()
  expect(api.calls(accept)).toHaveLength(1)
})

test('someone signed in with another address sees both and can sign out', async () => {
  const api = fakeApi('active')
  api.answer(open, invitation('sign_in', 'invited@example.test'))
  const user = userEvent.setup()
  render(<App />)

  expect(
    await screen.findByText(`คุณเข้าสู่ระบบด้วย ${email} แต่คำเชิญนี้ส่งถึง invited@example.test`),
  ).toBeVisible()
  expect(screen.queryByRole('button', { name: 'ตอบรับคำเชิญ' })).not.toBeInTheDocument()
  // The header has a sign-out button too; this is the one beside the invitation.
  await user.click(screen.getAllByRole('button', { name: 'ออกจากระบบ' })[1]!)

  expect(await heading('เข้าสู่ระบบ')).toBeVisible()
  expect(await screen.findByText('invited@example.test')).toBeVisible()
})

test.each([
  ['a link that no longer works', 400, 'invitation_invalid', 'ลิงก์คำเชิญนี้ใช้ไม่ได้'],
  ['an account that cannot join', 409, 'account_unavailable', 'บัญชีนี้เข้าร่วมไม่ได้'],
])('explains %s', async (_, status, code, message) => {
  const api = fakeApi()
  api.refuse(open, status, code)
  render(<App />)

  expect(await screen.findByRole('alert')).toHaveTextContent(message)
  expect(screen.queryByRole('button', { name: 'ตั้งค่าบัญชี' })).not.toBeInTheDocument()
})

test('says why accepting was refused, and can be left', async () => {
  const api = fakeApi('active')
  api.answer(open, invitation('sign_in'))
  api.refuse(accept, 409, 'account_unavailable')
  const user = userEvent.setup()
  render(<App />)

  await user.click(await button('ตอบรับคำเชิญ'))
  expect(await screen.findByRole('alert')).toHaveTextContent('บัญชีนี้เข้าร่วมไม่ได้')
  await user.click(await button('ไปหน้าแรก'))

  expect(await heading('พอร์ทัลแบรนด์')).toBeVisible()
  expect(await screen.findByText(/ยังไม่อยู่ในแบรนด์ใด/)).toBeVisible()
})

test('keeps the invitation on screen when the portal checks the session again', async () => {
  const api = fakeApi()
  api.answer(open, invitation('set_up'))
  api.refuse('POST /api/v1/brand/invitations/start-setup', 429, 'rate_limited')
  const user = userEvent.setup()
  render(<App />)
  const start = await button('ตั้งค่าบัญชี')

  // Coming back to the window asks about the session again.
  const session = 'GET /api/v1/brand/auth/session'
  const asked = api.calls(session).length
  act(() => {
    focusManager.setFocused(false)
    focusManager.setFocused(true)
  })
  await waitFor(() => expect(api.calls(session)).toHaveLength(asked + 1))
  await user.click(start)

  expect(await screen.findByRole('alert')).toHaveTextContent('รอ 1 นาที')
  expect(screen.getByText('ดอยทดสอบ')).toBeVisible()
  expect(api.calls(open)).toHaveLength(1)
})
