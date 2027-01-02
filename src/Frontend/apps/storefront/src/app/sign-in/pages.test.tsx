import type { components } from '@origin/api-client'
import { render, screen } from '@testing-library/react'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import PrivacyPage from '../privacy/page'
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
  providers: ['line', 'google'],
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

type Page = (props: {
  params: Promise<object>
  searchParams: Promise<Record<string, string>>
}) => Promise<unknown>

const load = (page: Page, query: Record<string, string> = {}) =>
  page({ params: Promise.resolve({}), searchParams: Promise.resolve(query) })
const open = async (page: Page, query?: Record<string, string>) =>
  render((await load(page, query)) as React.ReactElement)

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

const codesOff = { emailCodes: false }
const buttons = () => screen.queryAllByRole('button').map((item) => item.textContent)

test('with codes off, a visitor signs in only with a provider', async () => {
  answerWith({ ...codesOff, providers: ['line', 'facebook', 'google', 'microsoft'] })
  const { unmount } = await open(SignInPage)
  expect(buttons()).toEqual(['LINE', 'Facebook', 'Google', 'Microsoft'])
  expect(screen.queryByRole('textbox')).not.toBeInTheDocument()
  expect(screen.queryByText(/รหัส 6 หลัก|หรือใช้บัญชี/)).not.toBeInTheDocument()
  unmount()

  answerWith({ ...codesOff, providers: [] })
  await open(SignInPage)
  expect(buttons()).toEqual([])
  expect(screen.getByText(/ตอนนี้ยังเข้าสู่ระบบไม่ได้/)).toBeVisible()
})

test('with codes off, a consumer who is signed in confirms with a provider of the account', async () => {
  answerWith(codesOff, { email: 'a@example.test', providers: ['line'] })
  await open(SignInPage)

  expect(buttons()).toEqual(['LINE', 'ออกจากระบบ'])
})

test('with codes off, the code page leads to signing in and keeps the reason', async () => {
  answerWith(codesOff)

  await expect(load(CodePage)).rejects.toMatchObject({
    digest: expect.stringContaining(';/sign-in;') as string,
  })
  await expect(load(CodePage, { problem: 'email_codes_off' })).rejects.toMatchObject({
    digest: expect.stringContaining(';/sign-in?problem=email_codes_off;') as string,
  })
})

const noWayBack = /จะกลับเข้าบัญชีนี้ไม่ได้อีก/

test.each([
  ['a confirmed email', pending, true, ['เปิดบัญชี'], false],
  ['no email', { ...pending, email: null }, true, ['เปิดบัญชี'], true],
  [
    'an email that has an account',
    { ...pending, emailHasAccount: true },
    true,
    ['เปิดบัญชีใหม่โดยไม่ใช้อีเมล'],
    true,
  ],
  [
    'an email that has an account, and accounts paused',
    { ...pending, emailHasAccount: true },
    false,
    [],
    false,
  ],
])(
  'with codes off, after returning with %s, the choices are %4$j',
  async (_, pendingProvider, canOpenAccount, names, warns) => {
    answerWith({ ...codesOff, pendingProvider, canOpenAccount })
    await open(FinishPage)

    expect(buttons()).toEqual(names)
    expect(screen.queryAllByText(noWayBack)).toHaveLength(warns ? 1 : 0)
    expect(screen.getByRole('link', { name: /บัญชีอยู่แล้ว|บัญชีเดิม|วิธีอื่น/ })).toHaveAttribute(
      'href',
      '/sign-in',
    )
    expect(screen.queryByText(/รหัส/)).not.toBeInTheDocument()
  },
)

test('the privacy notice mentions codes only while they are on', async () => {
  answerWith({})
  const { unmount } = await open(PrivacyPage)
  expect(screen.getByText(/รหัสยืนยัน/)).toBeVisible()
  unmount()

  answerWith(codesOff)
  await open(PrivacyPage)
  expect(screen.queryByText(/รหัสยืนยัน|ขอรหัส/)).not.toBeInTheDocument()
})
