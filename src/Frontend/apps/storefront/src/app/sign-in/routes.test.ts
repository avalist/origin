// @vitest-environment node
import { NextRequest } from 'next/server'
import { afterEach, expect, test, vi } from 'vitest'
import { POST as signOut } from '../account/sign-out/route'
import { POST as send } from './code/send/route'
import { POST as verify } from './code/verify/route'
import { GET as done } from './done/route'
import { POST as openAccount } from './finish/open/route'
import { POST as startProvider } from './provider/route'

vi.mock('server-only', () => ({}))

afterEach(() => vi.unstubAllGlobals())

const origin = 'http://localhost:3000'

/** A form sent by a browser that also holds a cookie of a portal. */
const submit = (fields: Record<string, string>, cookie = '') =>
  new NextRequest(`${origin}/form`, {
    method: 'POST',
    headers: {
      Origin: origin,
      'X-Forwarded-For': '203.0.113.7',
      'User-Agent': 'Browser',
      'Accept-Language': 'th',
      Cookie: `__Host-origin-brand=seller; ${cookie}`,
    },
    body: new URLSearchParams(fields),
  })

/** Stands in for the API, and keeps what it was sent. */
function answerWith(status: number, body?: object, setCookies: string[] = []) {
  const api = vi.fn<typeof fetch>(() => {
    const headers = new Headers()
    for (const cookie of setCookies) headers.append('Set-Cookie', cookie)
    return Promise.resolve(new Response(body ? JSON.stringify(body) : null, { status, headers }))
  })
  vi.stubGlobal('fetch', api)
  return api
}

const problem = (status: number, code: string, errors?: object) => ({
  type: `urn:origin:error:${code}`,
  title: code,
  status,
  code,
  traceId: 'trace',
  ...(errors && { errors }),
})

test('asks for a code as the visitor, passes its cookie on and leads to the code page', async () => {
  const codeCookie = '__Host-origin-code=new; max-age=600; path=/; secure; samesite=lax; httponly'
  const api = answerWith(202, undefined, [codeCookie])

  const response = await send(
    submit(
      { email: 'a@example.test', return: '/products?q=ชา' },
      '__Host-origin-consumer=s; __Host-origin-code=c; __Host-origin-provider=p',
    ),
  )

  const [url, init] = api.mock.calls[0] ?? []
  expect(url).toBe('http://localhost:5018/api/v1/consumer/sign-in/code')
  expect(init?.body).toBe('{"email":"a@example.test","withProvider":false}')
  const sent = new Headers(init?.headers)
  expect(sent.get('Origin')).toBe(origin)
  expect(sent.get('X-Forwarded-For')).toBe('203.0.113.7')
  expect(sent.get('User-Agent')).toBe('Browser')
  expect(sent.get('Accept-Language')).toBeNull()
  expect(sent.get('Cookie')).toBe(
    '__Host-origin-consumer=s; __Host-origin-code=c; __Host-origin-provider=p',
  )
  expect(response.status).toBe(303)
  expect(response.headers.get('Location')).toBe('/sign-in/code')
  expect(response.headers.getSetCookie()).toEqual([
    `__Host-origin-return=${encodeURIComponent('/products?q=%E0%B8%8A%E0%B8%B2')}; Path=/; Max-Age=1800; HttpOnly; Secure; SameSite=Lax`,
    codeCookie,
  ])
})

test('a refused email comes back with a fixed code and without the email', async () => {
  answerWith(
    400,
    problem(400, 'validation_failed', { email: [{ code: 'email_invalid', message: 'x' }] }),
  )

  const response = await send(submit({ email: 'wrong@', withProvider: '1' }))

  expect(response.headers.get('Location')).toBe('/sign-in/finish?problem=email_invalid')
})

test('an account opens without the confirmed email only if the visitor asked for that', async () => {
  const api = answerWith(201)
  expect((await openAccount(submit({}))).headers.get('Location')).toBe('/sign-in/done')
  await openAccount(submit({ withoutEmail: '1' }))
  expect(api.mock.calls.map(([, init]) => init?.body)).toEqual([
    '{"withoutEmail":false}',
    '{"withoutEmail":true}',
  ])

  answerWith(409, problem(409, 'email_taken'))
  expect((await openAccount(submit({}))).headers.get('Location')).toBe(
    '/sign-in/finish?problem=email_taken',
  )
})

test('a code without its spaces signs in, and a wrong one stays on the page', async () => {
  const api = answerWith(200, { opened: false, canConnect: true })
  expect((await verify(submit({ code: ' 123 456 ' }))).headers.get('Location')).toBe(
    '/sign-in/finish',
  )
  expect(api.mock.calls[0]?.[1]?.body).toBe('{"code":"123456"}')

  answerWith(200, { opened: true, canConnect: false })
  expect((await verify(submit({ code: '123456' }))).headers.get('Location')).toBe('/sign-in/done')

  answerWith(400, problem(400, 'code_invalid'))
  expect((await verify(submit({ code: '000000' }))).headers.get('Location')).toBe(
    '/sign-in/code?problem=code_invalid',
  )
})

test.each([
  ['/products?q=tea', '/products?q=tea'],
  ['https://evil.example/', '/'],
  ['//evil.example', '/'],
  ['/\\evil.example', '/'],
  ['/\t/evil.example', '/'],
  ['/.//evil.example', '/'],
  ['/sign-in/code', '/'],
  ['/api/v1/public/x', '/'],
])('signing in with a provider from %j returns to %j', async (from, to) => {
  const started = await startProvider(submit({ provider: 'line', return: from }))
  expect(started.headers.get('Location')).toBe('/api/v1/consumer/providers/line/start')
  const kept = started.headers.getSetCookie()[0]?.split(';')[0] ?? ''

  const back = (cookie: string) =>
    done(new NextRequest(`${origin}/sign-in/done`, { headers: { Cookie: cookie } }))

  expect(back(kept).headers.get('Location')).toBe(to)
  // Also if somebody changed the cookie.
  const changed = back(`__Host-origin-return=${encodeURIComponent(from)}`)
  expect(changed.headers.get('Location')).toBe(to)
  expect(changed.headers.getSetCookie()[0]).toContain('__Host-origin-return=; Path=/; Max-Age=0')
})

test('signing out also removes the cookie of a session that ended earlier', async () => {
  answerWith(401, problem(401, 'unauthorized'))

  const response = await signOut(submit({}, '__Host-origin-consumer=old'))

  expect(response.headers.get('Location')).toBe('/')
  expect(response.headers.getSetCookie()[0]).toContain('__Host-origin-consumer=; Path=/; Max-Age=0')
  expect(response.headers.get('Clear-Site-Data')).toBe('"cache"')
})
