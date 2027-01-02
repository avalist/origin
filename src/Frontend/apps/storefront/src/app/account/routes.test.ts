// @vitest-environment node
import { NextRequest } from 'next/server'
import { afterEach, expect, test, vi } from 'vitest'
import { POST as confirmDelete } from './delete/confirm/route'
import { POST as disconnect } from './disconnect/route'
import { POST as sendCode } from './email/send/route'
import { POST as verifyCode } from './email/verify/route'
import { POST as signOutEverywhere } from './sign-out-everywhere/route'

vi.mock('server-only', () => ({}))

afterEach(() => vi.unstubAllGlobals())

const submit = (fields: Record<string, string> = {}) =>
  new NextRequest('http://localhost:3000/form', {
    method: 'POST',
    headers: { Origin: 'http://localhost:3000', Cookie: '__Host-origin-consumer=s' },
    body: new URLSearchParams(fields),
  })

/** Stands in for the API. It refuses with the code, or accepts. */
function answerWith(status: number, code?: string) {
  const api = vi.fn<typeof fetch>(() =>
    Promise.resolve(
      code
        ? Response.json({ type: 'x', title: 'x', status, code, traceId: 'x' }, { status })
        : new Response(null, { status }),
    ),
  )
  vi.stubGlobal('fetch', api)
  return api
}

const signInAgain = (page: string) =>
  `/sign-in?${new URLSearchParams({ from: page, problem: 'session_ended' })}`

test.each([
  [202, undefined, '/sign-in/code?from=email'],
  [429, 'code_limit', '/account/email?problem=code_limit'],
  [403, 'sign_in_not_fresh', '/account/email'],
  [401, 'unauthorized', signInAgain('/account/email')],
])(
  'asking for a code to a new email, answered with %i %s, leads to %s',
  async (status, code, to) => {
    answerWith(status, code)
    const response = await sendCode(submit({ email: 'new@example.test' }))
    expect(response.headers.get('Location')).toBe(to)
  },
)

test.each([
  [204, undefined, '/account?done=email'],
  [400, 'code_invalid', '/sign-in/code?from=email&problem=code_invalid'],
  [409, 'email_taken', '/sign-in/code?from=email&problem=email_taken'],
  [403, 'activity_unavailable', '/account/email?problem=activity_unavailable'],
])('the code for a new email, answered with %i %s, leads to %s', async (status, code, to) => {
  const api = answerWith(status, code)
  const response = await verifyCode(submit({ code: '123 456' }))
  expect(api.mock.calls[0]?.[1]?.body).toBe('{"code":"123456"}')
  expect(response.headers.get('Location')).toBe(to)
})

test('a provider is disconnected unless it is the last way in', async () => {
  const api = answerWith(204)
  const done = await disconnect(submit({ provider: 'line' }))
  expect(api.mock.calls[0]?.[0]).toBe('http://localhost:5018/api/v1/consumer/providers/line')
  expect(done.headers.get('Location')).toBe('/account?done=disconnected')

  answerWith(409, 'last_way_in')
  const refused = await disconnect(submit({ provider: 'line' }))
  expect(refused.headers.get('Location')).toBe('/account?problem=last_way_in')
})

test('signing out everywhere asks to sign in again if this session ended, because the others still work', async () => {
  answerWith(204)
  const done = await signOutEverywhere(submit())
  expect(done.headers.get('Location')).toBe('/')
  expect(done.headers.get('Clear-Site-Data')).toBe('"cache"')

  answerWith(401, 'unauthorized')
  const refused = await signOutEverywhere(submit())
  expect(refused.headers.get('Location')).toBe(signInAgain('/account'))
})

test('an account is deleted only with the tick', async () => {
  const api = answerWith(204)
  const unconfirmed = await confirmDelete(submit())
  expect(unconfirmed.headers.get('Location')).toBe('/account/delete?problem=not_confirmed')
  expect(api).not.toHaveBeenCalled()

  const done = await confirmDelete(submit({ confirmed: '1' }))
  expect(api.mock.calls[0]?.[1]?.method).toBe('DELETE')
  expect(done.headers.get('Location')).toBe('/account/delete?done=1')
  expect(done.headers.get('Clear-Site-Data')).toBe('"cache"')
})
