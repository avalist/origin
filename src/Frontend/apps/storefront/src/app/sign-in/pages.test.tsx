import type { components } from '@origin/api-client'
import { render, screen } from '@testing-library/react'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import CodePage from './code/page'
import FinishPage from './finish/page'
import SignInPage from './page'

type Schemas = components['schemas']

const visitor = vi.hoisted(() => ({
  headers: new Headers(),
  cookies: new Map<string, { value: string }>(),
}))
vi.mock('server-only', () => ({}))
vi.mock('next/server', () => ({ connection: () => Promise.resolve() }))
vi.mock('next/headers', () => ({
  headers: () => Promise.resolve(visitor.headers),
  cookies: () => Promise.resolve(visitor.cookies),
}))

beforeEach(() => {
  visitor.headers = new Headers()
  visitor.cookies = new Map()
})
afterEach(() => vi.unstubAllGlobals())

const guest: Schemas['ConsumerSignInResponse'] = {
  canOpenAccount: true,
  emailCodes: true,
  providers: ['google', 'line'],
  code: null,
  pendingProvider: null,
}

/** Stands in for the API. Without a session it answers as it does to a guest. */
const answerWith = (
  signIn: Partial<Schemas['ConsumerSignInResponse']>,
  session?: Partial<Schemas['ConsumerSessionResponse']>,
) =>
  vi.stubGlobal('fetch', (url: string) => {
    if (url.endsWith('/sign-in')) return Promise.resolve(Response.json({ ...guest, ...signIn }))
    if (session)
      return Promise.resolve(
        Response.json({ email: null, providers: [], isFresh: true, freshUntil: '', ...session }),
      )
    const problem = { type: 'x', title: 'x', status: 401, code: 'unauthorized', traceId: 'x' }
    return Promise.resolve(Response.json(problem, { status: 401 }))
  })

const open = async (
  page: (props: {
    params: Promise<object>
    searchParams: Promise<Record<string, string>>
  }) => Promise<unknown>,
  query: Record<string, string> = {},
) =>
  render(
    (await page({
      params: Promise.resolve({}),
      searchParams: Promise.resolve(query),
    })) as React.ReactElement,
  )

const button = (name: string) => screen.queryByRole('button', { name })
const returnField = () => document.querySelector<HTMLInputElement>('[name="return"]')?.value

test('a visitor can read the privacy notice before the first button', async () => {
  visitor.headers.set('Referer', 'http://localhost:3000/products?q=tea')
  answerWith({})
  await open(SignInPage)

  const link = screen.getByRole('link', { name: 'ประกาศความเป็นส่วนตัว' })
  expect(link).toHaveAttribute('href', '/privacy')
  const first = screen.getAllByRole('button')[0]!
  expect(link.compareDocumentPosition(first)).toBe(Node.DOCUMENT_POSITION_FOLLOWING)
  expect(button('Google')).toBeVisible()
  expect(button('Facebook')).not.toBeInTheDocument()
  expect(returnField()).toBe('/products?q=tea')
})

test('a visitor who cancelled at a provider still returns to their page', async () => {
  visitor.headers.set('Referer', 'https://accounts.google.com/')
  visitor.cookies.set('__Host-origin-return', { value: '/brands' })
  answerWith({})
  await open(SignInPage, { problem: 'provider_cancelled' })

  expect(screen.getByRole('alert')).toHaveTextContent('คุณยกเลิกก่อนเข้าสู่ระบบเสร็จ')
  expect(returnField()).toBe('/brands')
})

test('a page of another website is never returned to', async () => {
  visitor.headers.set('Referer', 'https://evil.example/products')
  answerWith({ canOpenAccount: false })
  await open(SignInPage, { problem: '<b>made up</b>' })

  expect(returnField()).toBe('/')
  expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  expect(screen.getByText(/ตอนนี้ยังเปิดบัญชีใหม่ไม่ได้/)).toBeVisible()
})

test('a consumer who is signed in sees only the ways of their account', async () => {
  answerWith({}, { email: 'a@example.test', providers: ['line'] })
  await open(SignInPage)

  expect(screen.getByRole('heading', { name: 'ยืนยันว่าเป็นคุณ' })).toBeVisible()
  expect(button('ส่งรหัสไปที่อีเมลนี้')).toBeVisible()
  expect(button('LINE')).toBeVisible()
  expect(button('Google')).not.toBeInTheDocument()
  expect(button('ออกจากระบบ')).toBeVisible()
})

test('the code page names the address, and offers a new code when the old one ended', async () => {
  const code = { sentTo: 'a@example.test', purpose: 'sign_in', expiresAt: '2027-01-02T00:00:00Z' }
  answerWith({ code })
  const { unmount } = await open(CodePage, { problem: 'code_invalid' })

  expect(screen.getByText('a@example.test')).toBeVisible()
  expect(screen.getByLabelText('รหัส 6 หลัก')).toHaveAccessibleDescription(/รหัสไม่ถูกต้อง/)
  expect(button('ส่งรหัสใหม่')).toBeVisible()
  unmount()

  answerWith({})
  await open(CodePage)
  expect(screen.getByRole('link', { name: 'ขอรหัสใหม่' })).toHaveAttribute('href', '/sign-in')
})

test('a code for a new email of the account is confirmed there', async () => {
  const code = { sentTo: 'new@example.test', purpose: 'change_email', expiresAt: '' }
  answerWith({ code }, {})
  const { unmount } = await open(CodePage, { from: 'email', problem: 'email_taken' })

  expect(screen.getByRole('alert')).toHaveTextContent('อีเมลนี้มีบัญชีอยู่แล้ว')
  expect(button('ยืนยัน')!.closest('form')).toHaveAttribute('action', '/account/email/verify')
  expect(button('ส่งรหัสใหม่')!.closest('form')).toHaveAttribute('action', '/account/email/send')
  unmount()

  answerWith({}, {})
  await open(CodePage, { from: 'email' })
  expect(screen.getByRole('link', { name: 'ขอรหัสใหม่' })).toHaveAttribute('href', '/account/email')
})

test('a guest whom the account page led here returns there', async () => {
  visitor.headers.set('Referer', 'http://localhost:3000/products?q=tea')
  answerWith({})
  const { unmount } = await open(SignInPage, { from: '/account/delete' })
  expect(returnField()).toBe('/account/delete')
  unmount()

  await open(SignInPage, { from: 'https://evil.example/' })
  expect(returnField()).toBe('/products?q=tea')
})

const pending = { provider: 'google', email: 'a@example.test', emailHasAccount: false }

test.each([
  ['a confirmed email', { pendingProvider: pending }, undefined, ['เปิดบัญชี']],
  [
    'an email that has an account',
    { pendingProvider: { ...pending, emailHasAccount: true } },
    undefined,
    ['ส่งรหัสไปที่อีเมลนี้'],
  ],
  [
    'no email',
    { pendingProvider: { ...pending, email: null } },
    undefined,
    ['ส่งรหัส', 'เปิดบัญชีโดยไม่ใช้อีเมล'],
  ],
  ['accounts paused', { pendingProvider: pending, canOpenAccount: false }, undefined, []],
  ['somebody signed in', { pendingProvider: pending }, {}, ['เชื่อมกับบัญชีนี้', 'ไม่เชื่อม']],
  [
    'an account with another Google account',
    { pendingProvider: pending },
    { providers: ['google'] },
    ['ไม่เชื่อม'],
  ],
])(
  'after returning from a provider with %s, the choices are %4$j',
  async (_, signIn, session, names) => {
    answerWith(signIn, session)
    await open(FinishPage)

    expect(screen.queryAllByRole('button').map((item) => item.textContent)).toEqual(names)
  },
)
