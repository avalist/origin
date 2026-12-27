import { focusManager } from '@tanstack/react-query'
import { act, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, test } from 'vitest'
import { App } from './App'
import { email, fakeApi, recoveryCodes } from './fake-api'

const password = 'correct horse battery'

beforeEach(() => window.history.replaceState(null, '', '/'))
afterEach(() => focusManager.setFocused(undefined))

const heading = (name: string) => screen.findByRole('heading', { level: 1, name })

/** Coming back to the window is one of the times the portal asks the server about the session. */
const returnToWindow = () =>
  act(() => {
    focusManager.setFocused(false)
    focusManager.setFocused(true)
  })

async function fillSignIn(user: ReturnType<typeof userEvent.setup>) {
  await user.type(await screen.findByLabelText('อีเมล'), email)
  await user.type(screen.getByLabelText('รหัสผ่าน'), `${password}{Enter}`)
}

test('signs in with a password and a code, sending a fresh CSRF token each time', async () => {
  const api = fakeApi()
  const user = userEvent.setup()
  render(<App />)

  await fillSignIn(user)
  expect(await heading('ยืนยันตัวตน')).toHaveFocus()
  await user.type(screen.getByRole('textbox'), '123 456{Enter}')

  expect(await heading('พอร์ทัลผู้ดูแลระบบ')).toBeVisible()
  expect(screen.getByText(email)).toBeVisible()
  const posts = api.sent.filter((call) => call.route.startsWith('POST'))
  expect(posts.map(({ body, csrfToken }) => ({ body, csrfToken }))).toEqual([
    { body: { email, password }, csrfToken: 'token-1' },
    { body: { code: '123456' }, csrfToken: 'token-2' },
  ])
  // The session lives only in the HttpOnly cookie, which scripts cannot read.
  expect([localStorage.length, sessionStorage.length]).toEqual([0, 0])
})

test.each([
  ['a refused sign-in', 401, 'sign_in_failed', 'เข้าสู่ระบบไม่ได้'],
  ['too many attempts', 429, 'rate_limited', 'รอ 1 นาที'],
  ['a stale CSRF token', 403, 'csrf_invalid', 'โหลดหน้านี้ใหม่'],
])('explains %s without leaving the page', async (_, status, code, message) => {
  const api = fakeApi()
  api.refuse('POST /api/v1/admin/auth/sign-in', status, code)
  const user = userEvent.setup()
  render(<App />)

  await fillSignIn(user)

  expect(await screen.findByRole('alert')).toHaveTextContent(message)
  expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('เข้าสู่ระบบ')
  expect(api.calls('POST /api/v1/admin/auth/sign-in')).toHaveLength(1)
})

test('a password alone shows no admin page', async () => {
  const api = fakeApi('mfa_required')
  window.history.replaceState(null, '', '/anything')
  render(<App />)

  expect(await heading('ยืนยันตัวตน')).toBeVisible()
  expect(screen.queryByText(email)).not.toBeInTheDocument()
  expect(api.calls('GET /api/v1/platform/status')).toHaveLength(0)
})

test('a recovery code leads to a new authenticator and new recovery codes', async () => {
  const api = fakeApi('mfa_required')
  const user = userEvent.setup()
  render(<App />)

  await user.click(await screen.findByRole('button', { name: 'ใช้รหัสกู้คืน' }))
  await user.type(screen.getByLabelText('รหัสกู้คืน'), 'cccc-3333{Enter}')

  expect(await screen.findByRole('img', { name: /QR/ })).toBeVisible()
  expect(screen.getByText('ABCD EFGH')).toBeVisible()
  expect(screen.queryByLabelText(/รหัสผ่าน/)).not.toBeInTheDocument()
  await user.type(screen.getByLabelText('รหัส 6 หลักจากแอป'), '654321{Enter}')

  expect(await heading('รหัสกู้คืน')).toBeVisible()
  expect(api.calls('POST /api/v1/admin/auth/enrollment')[0]?.body).toEqual({
    code: '654321',
    password: null,
  })
})

test('first setup sets a password and shows the recovery codes until they are saved', async () => {
  const api = fakeApi()
  const user = userEvent.setup()
  render(<App />)

  await user.click(await screen.findByRole('link', { name: 'ตั้งค่าบัญชีใหม่ด้วยรหัสตั้งค่า' }))
  await user.type(screen.getByLabelText('อีเมล'), email)
  await user.type(screen.getByLabelText('รหัสตั้งค่า'), 'setup-code{Enter}')

  await user.type(await screen.findByLabelText('รหัส 6 หลักจากแอป'), '123456')
  await user.type(screen.getByLabelText(/^รหัสผ่านใหม่/), 'too short')
  await user.type(screen.getByLabelText('ยืนยันรหัสผ่านใหม่'), 'different{Enter}')
  expect(screen.getByLabelText(/^รหัสผ่านใหม่/)).toHaveAccessibleDescription(/อย่างน้อย 12/)
  expect(screen.getByLabelText('ยืนยันรหัสผ่านใหม่')).toHaveAccessibleDescription(/ไม่ตรงกัน/)
  expect(api.calls('POST /api/v1/admin/auth/enrollment')).toHaveLength(0)

  for (const label of [/^รหัสผ่านใหม่/, /^ยืนยันรหัสผ่านใหม่/]) {
    await user.clear(screen.getByLabelText(label))
    await user.type(screen.getByLabelText(label), password)
  }
  await user.click(screen.getByRole('button', { name: 'ยืนยัน' }))

  expect(await heading('รหัสกู้คืน')).toBeVisible()
  for (const code of recoveryCodes) expect(screen.getByText(code)).toBeVisible()
  expect(screen.getByRole('link', { name: 'ดาวน์โหลด' })).toHaveAttribute(
    'href',
    `data:text/plain;charset=utf-8,${encodeURIComponent(recoveryCodes.join('\n'))}`,
  )
  await user.click(screen.getByRole('button', { name: 'คัดลอก' }))
  expect(await navigator.clipboard.readText()).toBe(recoveryCodes.join('\n'))
  // Another read of the session must not take the codes away.
  returnToWindow()

  const next = screen.getByRole('button', { name: 'ไปหน้าผู้ดูแลระบบ' })
  expect(next).toBeDisabled()
  await user.click(screen.getByRole('checkbox'))
  await user.click(next)

  expect(await heading('พอร์ทัลผู้ดูแลระบบ')).toBeVisible()
  expect(screen.queryByText(recoveryCodes[0]!)).not.toBeInTheDocument()
  expect(api.calls('GET /api/v1/admin/auth/enrollment')).toHaveLength(1)
})

test('signing out returns to sign-in with nothing private left', async () => {
  fakeApi('active')
  const user = userEvent.setup()
  render(<App />)

  await user.click(await screen.findByRole('button', { name: 'ออกจากระบบ' }))

  expect(await heading('เข้าสู่ระบบ')).toBeVisible()
  expect(screen.queryByText(email)).not.toBeInTheDocument()
  expect(screen.queryByRole('alert')).not.toBeInTheDocument()
})

test('an ended session returns to sign-in and says so', async () => {
  const api = fakeApi('active')
  render(<App />)
  expect(await screen.findByText(email)).toBeVisible()

  api.expire()
  returnToWindow()

  expect(await screen.findByRole('alert')).toHaveTextContent('เซสชันหมดอายุ')
  expect(screen.queryByText(email)).not.toBeInTheDocument()
})

test('a step on an ended session returns to sign-in', async () => {
  const api = fakeApi('mfa_required')
  const user = userEvent.setup()
  render(<App />)
  await screen.findByRole('textbox')

  api.expire()
  await user.type(screen.getByRole('textbox'), '123456{Enter}')

  expect(await screen.findByRole('alert')).toHaveTextContent('เซสชันหมดอายุ')
  expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('เข้าสู่ระบบ')
})

test('offers to try again when the session cannot be read', async () => {
  const api = fakeApi()
  api.fail('GET /api/v1/admin/auth/session')
  const user = userEvent.setup()
  render(<App />)

  const retry = await screen.findByRole('button', { name: 'ลองอีกครั้ง' })
  expect(screen.getByRole('alert')).toHaveTextContent('trace-1')
  api.recover('GET /api/v1/admin/auth/session')
  await user.click(retry)

  expect(await heading('เข้าสู่ระบบ')).toBeVisible()
})
