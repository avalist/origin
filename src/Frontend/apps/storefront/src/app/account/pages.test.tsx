import type { components } from '@origin/api-client'
import { render, screen } from '@testing-library/react'
import type { ReactElement } from 'react'
import { afterEach, expect, test, vi } from 'vitest'
import DeletePage from './delete/page'
import EmailPage from './email/page'
import AccountPage from './page'

type Schemas = components['schemas']

vi.mock('server-only', () => ({}))
vi.mock('next/server', () => ({ connection: () => Promise.resolve() }))
vi.mock('next/headers', () => ({
  headers: () => Promise.resolve(new Headers()),
  cookies: () => Promise.resolve(new Map()),
}))

afterEach(() => vi.unstubAllGlobals())

/** Stands in for the API. Without a session it answers as it does to a guest. */
const answerWith = (
  session?: Partial<Schemas['ConsumerSessionResponse']>,
  signIn: Partial<Schemas['ConsumerSignInResponse']> = {},
) =>
  vi.stubGlobal('fetch', (url: string) => {
    if (url.endsWith('/sign-in'))
      return Promise.resolve(
        Response.json({
          canOpenAccount: true,
          emailCodes: true,
          providers: ['google', 'line'],
          code: null,
          pendingProvider: null,
          ...signIn,
        }),
      )
    if (session)
      return Promise.resolve(
        Response.json({
          email: 'a@example.test',
          providers: ['line'],
          emailCodes: true,
          isFresh: true,
          freshUntil: '',
          ...session,
        }),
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
  render((await load(page, query)) as ReactElement)

const button = (name: string) => screen.queryByRole('button', { name })
const link = (name: string) => screen.queryByRole('link', { name })
const noEmail = /จะกลับเข้าบัญชีนี้ไม่ได้อีก/

test('the account shows its email and providers, and how to change them', async () => {
  answerWith({})
  await open(AccountPage, { done: 'email' })

  expect(screen.getByRole('status')).toHaveTextContent('บันทึกอีเมลแล้ว')
  expect(screen.getByText('a@example.test')).toBeVisible()
  expect(screen.queryByText(noEmail)).not.toBeInTheDocument()
  expect(link('เปลี่ยนอีเมล')).toHaveAttribute('href', '/account/email')
  expect(button('เชื่อม Google')).toBeVisible()
  expect(button('เลิกเชื่อม LINE')).toBeVisible()
  expect(button('ออกจากระบบทุกอุปกรณ์')).toBeVisible()
  expect(link('ลบบัญชี')).toHaveAttribute('href', '/account/delete')
})

test('an account without an email warns that it cannot be recovered without its provider', async () => {
  answerWith({ email: null })
  await open(AccountPage, { problem: 'last_way_in' })

  expect(screen.getByText(noEmail)).toHaveTextContent('LINE')
  expect(link('เพิ่มอีเมล')).toBeVisible()
  expect(screen.getByRole('alert')).toHaveTextContent('นี่เป็นทางเดียวที่เข้าบัญชีนี้ได้')
})

test('with codes off, the email cannot be changed, and one provider alone gives a warning', async () => {
  answerWith({ emailCodes: false })
  const { unmount } = await open(AccountPage)
  expect(screen.getByText('a@example.test')).toBeVisible()
  expect(link('เปลี่ยนอีเมล')).not.toBeInTheDocument()
  expect(screen.getByText(noEmail)).toHaveTextContent(/LINE.*เชื่อมผู้ให้บริการอื่น/)
  unmount()

  answerWith({ emailCodes: false, email: null, providers: ['line', 'google'] })
  await open(AccountPage)
  expect(link('เพิ่มอีเมล')).not.toBeInTheDocument()
  expect(screen.queryByText(noEmail)).not.toBeInTheDocument()
})

test('with codes off, the page for the email leads to the account', async () => {
  answerWith({ emailCodes: false })

  await expect(load(EmailPage)).rejects.toMatchObject({
    digest: expect.stringContaining(';/account;') as string,
  })
})

test('while accounts are paused, a provider can only be disconnected', async () => {
  answerWith({}, { canOpenAccount: false })
  await open(AccountPage)

  expect(link('เปลี่ยนอีเมล')).not.toBeInTheDocument()
  expect(button('เชื่อม Google')).not.toBeInTheDocument()
  expect(button('เลิกเชื่อม LINE')).toBeVisible()
})

test.each([
  ['/account', AccountPage, 'เลิกเชื่อม LINE'],
  ['/account/email', EmailPage, 'ส่งรหัส'],
  ['/account/delete', DeletePage, 'ลบบัญชีถาวร'],
])('%s needs a fresh sign-in, and leads there and back', async (path, page, change) => {
  const signIn = `/sign-in?${new URLSearchParams({ from: path })}`
  answerWith({})
  const { unmount } = await open(page)
  expect(button(change)).toBeVisible()
  unmount()

  answerWith({ isFresh: false })
  await open(page)
  expect(button(change)).not.toBeInTheDocument()
  expect(link('ยืนยันว่าเป็นคุณ')).toHaveAttribute('href', signIn)

  answerWith()
  await expect(load(page)).rejects.toMatchObject({
    digest: expect.stringContaining(signIn) as string,
  })
})

test('deleting says what goes and what stays, and afterwards that it is done', async () => {
  answerWith({})
  const { unmount } = await open(DeletePage, { problem: 'not_confirmed' })
  expect(screen.getByRole('alert')).toHaveTextContent('ติ๊กยืนยันก่อนลบบัญชี')
  expect(screen.getByText('ลบแล้วกู้คืนไม่ได้')).toBeVisible()
  expect(screen.getByRole('checkbox')).toBeRequired()
  expect(screen.getByText(/Authorized apps/)).toBeVisible()
  expect(screen.queryByText(/บัญชี Google/)).not.toBeInTheDocument()
  unmount()

  answerWith()
  await open(DeletePage, { done: '1' })
  expect(screen.getByRole('heading', { name: 'ลบบัญชีแล้ว' })).toBeVisible()
})
