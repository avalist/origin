import { vi } from 'vitest'

export const email = 'owner@example.test'
export const recoveryCodes = ['aaaa-1111', 'bbbb-2222']

type Stage = 'mfa_required' | 'setup' | 'active'

const brand = { id: 'brand-1', name: 'ดอยทดสอบ', isInactive: false }
const noContent = () => new Response(null, { status: 204 })
const problem = (status: number, code: string, errors?: Record<string, { code: string }[]>) =>
  Response.json(
    {
      type: 'about:blank',
      title: 'Error',
      status,
      code,
      traceId: 'trace-1',
      errors:
        errors &&
        Object.fromEntries(
          Object.entries(errors).map(([field, all]) => [
            field,
            all.map((error) => ({ ...error, message: 'Error' })),
          ]),
        ),
    },
    { status, headers: { 'Content-Type': 'application/problem+json' } },
  )

export const access = (role: 'owner' | 'staff' | null, rights: string[] = []) => ({
  brand: role && brand,
  role,
  rights,
})

export const member = (id: string, address: string, rights: string[] = [], version = 1) => ({
  id,
  email: address,
  role: 'staff',
  rights,
  version,
  startedAt: '2026-12-01T00:00:00Z',
})

/** Stands in for the brand API. Like the server, it decides which step the session is at. */
export function fakeApi(initial?: Stage) {
  let stage: Stage | undefined = initial
  const sent: { route: string; body: unknown }[] = []
  /** Answers that replace the normal ones, by route. */
  const answers = new Map<string, () => Response | Promise<Response>>()
  const to = (next: Stage) => {
    stage = next
    return Response.json({ stage })
  }
  const signedIn = (answer: () => Response) =>
    stage ? answer() : problem(401, 'authentication_required')

  const routes: Record<string, () => Response> = {
    'GET /api/v1/platform/status': () => Response.json({ name: 'origin', apiVersion: 'v1' }),
    'GET /api/v1/brand/auth/csrf': () => Response.json({ token: 'csrf' }),
    'GET /api/v1/brand/auth/session': () =>
      signedIn(() => Response.json({ stage, email, expiresAt: '2027-01-01T00:00:00Z' })),
    'POST /api/v1/brand/auth/sign-in': () => to('mfa_required'),
    'POST /api/v1/brand/auth/verify-code': () => signedIn(() => to('active')),
    'GET /api/v1/brand/auth/enrollment': () =>
      signedIn(() =>
        Response.json({
          secret: 'ABCDEFGH',
          uri: 'otpauth://totp/test?secret=ABCDEFGH',
          needsPassword: true,
        }),
      ),
    'POST /api/v1/brand/auth/enrollment': () =>
      signedIn(() => {
        stage = 'active'
        return Response.json({ stage, recoveryCodes })
      }),
    'POST /api/v1/brand/auth/sign-out': () =>
      signedIn(() => {
        stage = undefined
        return noContent()
      }),
    'POST /api/v1/brand/invitations/start-setup': () => {
      stage = 'setup'
      return noContent()
    },
    'GET /api/v1/brand/access': () => signedIn(() => Response.json(access(null))),
    // The home page of an owner reads this.
    'GET /api/v1/brand/enforcement': () => signedIn(() => Response.json([])),
  }

  const fetchMock = vi.fn<typeof fetch>((input, init) => {
    // The api-client always passes a path as a string.
    const route = `${init?.method ?? 'GET'} ${input as string}`
    // Anything but text is a file, which is kept as it is.
    const body: unknown = typeof init?.body === 'string' ? JSON.parse(init.body) : init?.body
    sent.push({ route, body })
    const answer = answers.get(route) ?? routes[route]
    return Promise.resolve(answer ? answer() : problem(404, 'not_found'))
  })
  vi.stubGlobal('fetch', fetchMock)

  return {
    /** Replaces the answer of a route, or adds one. */
    answer: (route: string, body: () => unknown) => answers.set(route, () => Response.json(body())),
    /** The same for an answer that is not JSON, or that comes later. */
    respond: (route: string, answer: () => Response | Promise<Response>) =>
      answers.set(route, answer),
    succeed: (route: string) => answers.set(route, noContent),
    refuse: (
      route: string,
      status: number,
      code: string,
      errors?: Record<string, { code: string }[]>,
    ) => answers.set(route, () => problem(status, code, errors)),
    calls: (route: string) => sent.filter((call) => call.route === route),
    bodies: (route: string) => sent.filter((call) => call.route === route).map((call) => call.body),
  }
}
