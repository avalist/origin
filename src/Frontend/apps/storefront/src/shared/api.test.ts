import { connection } from 'next/server'
import { afterEach, expect, test, vi } from 'vitest'
import { getApi } from './api'

vi.mock('server-only', () => ({}))
vi.mock('next/headers', () => ({
  headers: () => Promise.resolve(new Headers()),
  cookies: () =>
    Promise.resolve(
      new Map([
        ['__Host-origin-consumer', { value: 'consumer' }],
        ['__Host-origin-admin', { value: 'operator' }],
      ]),
    ),
}))
vi.mock('next/server', () => ({ connection: vi.fn(() => Promise.resolve()) }))

afterEach(() => vi.unstubAllEnvs())

test('waits for a request, then calls the address set for this process as the consumer, without caching', async () => {
  const fetchMock = vi.fn<typeof fetch>(() =>
    Promise.resolve(Response.json({ name: 'origin', apiVersion: 'v1' })),
  )
  vi.stubGlobal('fetch', fetchMock)
  vi.stubEnv('API_HTTP', 'http://api.internal:8080')

  const api = await getApi()
  expect(connection).toHaveBeenCalledOnce()
  await api.get('/api/v1/platform/status')

  const [url, init] = fetchMock.mock.calls[0] ?? []
  expect(url).toBe('http://api.internal:8080/api/v1/platform/status')
  expect(init?.cache).toBe('no-store')
  // The cookie of a portal arrives too, because all run on one host here.
  expect(new Headers(init?.headers).get('Cookie')).toBe('__Host-origin-consumer=consumer')
})
