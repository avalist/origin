import { vi } from 'vitest'
import { brandId, verification } from './test-data'

export const email = 'operator@example.test'
export const recoveryCodes = ['aaaa-1111', 'bbbb-2222']

type Stage = 'mfa_required' | 'enrolling' | 'setup' | 'active'

const problem = (status: number, code: string) =>
  Response.json(
    { type: 'about:blank', title: 'Error', status, code, traceId: 'trace-1' },
    { status, headers: { 'Content-Type': 'application/problem+json' } },
  )

/** Stands in for the API. Like the server, it decides which step the session is at. */
export function fakeApi(initial?: Stage) {
  let stage: Stage | undefined = initial
  let tokens = 0
  const sent: { route: string; body: unknown; csrfToken: string | undefined }[] = []
  /** Answers that replace the normal ones, by route. */
  const refusals = new Map<string, () => Response | Promise<Response>>()
  const to = (next: Stage) => {
    stage = next
    return Response.json({ stage })
  }
  const signedIn = (answer: () => Response) =>
    stage ? answer() : problem(401, 'authentication_required')

  const nothing = () => signedIn(() => Response.json({ items: [], nextCursor: null }))

  const routes: Record<string, () => Response> = {
    // The menu and the home page read these. A test about one of them gives its own answer.
    'GET /api/v1/admin/notices': nothing,
    'GET /api/v1/admin/failed-work': nothing,
    'GET /api/v1/admin/brands': nothing,
    'GET /api/v1/admin/reviews': nothing,
    'GET /api/v1/admin/listings': nothing,
    'GET /api/v1/admin/campaigns': nothing,
    // The brand page has a section about it.
    [`GET /api/v1/admin/brands/${brandId}/verification`]: () =>
      signedIn(() => Response.json(verification())),
    [`GET /api/v1/admin/brands/${brandId}/enforcement`]: () => signedIn(() => Response.json([])),
    'GET /api/v1/admin/stage-controls': () =>
      signedIn(() =>
        Response.json({
          environment: 'test',
          recoveryPeriod: 'period-1',
          recoveryHold: 'off',
          activities: [],
        }),
      ),
    'GET /api/v1/platform/status': () => Response.json({ name: 'origin', apiVersion: 'v1' }),
    'GET /api/v1/admin/auth/csrf': () => Response.json({ token: `token-${++tokens}` }),
    'GET /api/v1/admin/auth/session': () =>
      signedIn(() => Response.json({ stage, email, expiresAt: '2027-01-01T00:00:00Z' })),
    'POST /api/v1/admin/auth/sign-in': () => to('mfa_required'),
    'POST /api/v1/admin/auth/verify-code': () => signedIn(() => to('active')),
    'POST /api/v1/admin/auth/recovery-code': () => signedIn(() => to('enrolling')),
    'POST /api/v1/admin/auth/setup': () => to('setup'),
    'GET /api/v1/admin/auth/enrollment': () =>
      signedIn(() =>
        Response.json({
          secret: 'ABCDEFGH',
          uri: 'otpauth://totp/test?secret=ABCDEFGH',
          needsPassword: stage === 'setup',
        }),
      ),
    'POST /api/v1/admin/auth/enrollment': () =>
      signedIn(() => {
        stage = 'active'
        return Response.json({ stage, recoveryCodes })
      }),
    'POST /api/v1/admin/auth/sign-out': () =>
      signedIn(() => {
        stage = undefined
        return new Response(null, { status: 204 })
      }),
  }

  const fetchMock = vi.fn<typeof fetch>((input, init) => {
    // The api-client always passes a path as a string.
    const route = `${init?.method ?? 'GET'} ${input as string}`
    const headers = init?.headers as Record<string, string> | undefined
    sent.push({
      route,
      body: typeof init?.body === 'string' ? JSON.parse(init.body) : undefined,
      csrfToken: headers?.['X-CSRF-Token'],
    })
    const answer = refusals.get(route) ?? routes[route]
    return Promise.resolve(answer ? answer() : problem(404, 'not_found'))
  })
  vi.stubGlobal('fetch', fetchMock)

  return {
    sent,
    /** Ends the session on the server, as time or an administrator would. */
    expire: () => {
      stage = undefined
    },
    refuse: (route: string, status: number, code: string) =>
      refusals.set(route, () => problem(status, code)),
    fail: (route: string) => refusals.set(route, () => problem(500, 'unexpected')),
    /** Replaces the answer of a route, or adds one. */
    answer: (route: string, answer: () => Response | Promise<Response>) =>
      refusals.set(route, answer),
    recover: (route: string) => refusals.delete(route),
    calls: (route: string) => sent.filter((call) => call.route === route),
  }
}
