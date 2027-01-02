import { createServer, type RequestListener, type Server } from 'node:http'
import type { AddressInfo } from 'node:net'
import { afterEach, describe, expect, expectTypeOf, test } from 'vitest'
import {
  ApiConnectionError,
  createApiClient,
  ProblemDetailsError,
  type ApiProblem,
  type components,
} from '../src/index'

/** A contract with the shapes that the platform's first endpoint does not have yet. */
interface SamplePaths {
  '/api/v1/items': {
    get: {
      parameters: { query?: { page?: number; tag?: string[] }; path?: never }
      requestBody?: never
      responses: { 200: { content: { 'application/json': string[] } } }
    }
    post: {
      requestBody: { content: { 'application/json': { name: string } } }
      responses: { 201: { content: { 'application/json': { id: string } } } }
    }
  }
  '/api/v1/items/{id}': {
    get: {
      parameters: { query?: never; path: { id: string } }
      requestBody?: never
      responses: { 200: { content: { 'application/json': { id: string } } } }
    }
    delete: {
      parameters: { path: { id: string } }
      responses: { 204: { content?: never } }
    }
  }
  '/api/v1/files': {
    post: {
      parameters: { query: { type: string } }
      requestBody: { content: { '*/*': string } }
      responses: { 200: { content: { 'application/json': { id: string } } } }
    }
  }
  '/api/v1/images': {
    post: {
      requestBody: {
        content: { 'multipart/form-data': { file: string; confirmed: boolean; version: number } }
      }
      responses: { 200: { content: { 'application/json': { id: string } } } }
    }
  }
  '/api/v1/files/{id}': {
    get: {
      parameters: { path: { id: string } }
      responses: { 200: { content: { 'application/pdf': string } } }
    }
  }
}

const problem: ApiProblem = {
  type: 'urn:origin:error:validation_failed',
  title: 'Request is not valid',
  status: 400,
  code: 'validation_failed',
  traceId: '00-trace',
  errors: { email: [{ code: 'email_invalid', message: 'Enter a valid email address' }] },
}

let server: Server | undefined
let requests: { method?: string; url?: string; contentType?: string; body: string }[] = []

afterEach(() => {
  server?.closeAllConnections()
  server?.close()
  requests = []
})

/** Starts a real HTTP server, so aborts, timeouts and dropped connections behave as they do in production. */
async function serve(respond: RequestListener) {
  server = createServer((request, response) => {
    let body = ''
    request.setEncoding('utf8')
    request.on('data', (chunk: string) => (body += chunk))
    request.on('end', () => {
      const { method, url, headers } = request
      requests.push({ method, url, contentType: headers['content-type'], body })
      respond(request, response)
    })
  })
  await new Promise<void>((resolve) => server!.listen(0, '127.0.0.1', resolve))
  return `http://127.0.0.1:${(server.address() as AddressInfo).port}`
}

const answer =
  (status: number, body?: unknown, contentType = 'application/json'): RequestListener =>
  (_, response) => {
    response.writeHead(status, { 'Content-Type': contentType })
    response.end(typeof body === 'string' ? body : body === undefined ? '' : JSON.stringify(body))
  }

const failure = (promise: Promise<unknown>) =>
  promise.then(
    () => expect.unreachable('The request should fail.'),
    (error: unknown) => error,
  )

describe('requests', () => {
  test('reads a success with the type from the contract', async () => {
    const api = createApiClient({
      baseUrl: await serve(answer(200, { name: 'origin', apiVersion: 'v1' })),
    })

    const status = await api.get('/api/v1/platform/status')

    expectTypeOf(status).toEqualTypeOf<components['schemas']['PlatformStatusResponse']>()
    expect(status).toEqual({ name: 'origin', apiVersion: 'v1' })
    expect(requests).toEqual([{ method: 'GET', url: '/api/v1/platform/status', body: '' }])
  })

  test('shows the headers of every answer, also of a refusal', async () => {
    const setCookies: string[][] = []
    const api = createApiClient<SamplePaths>({
      baseUrl: await serve((_, response) => {
        response.setHeader('Set-Cookie', ['a=1; Path=/', 'b=2; Path=/'])
        answer(400, problem, 'application/problem+json')(_, response)
      }),
      onResponseHeaders: (headers) => setCookies.push(headers.getSetCookie()),
    })

    await failure(api.post('/api/v1/items', { body: { name: 'กาแฟ' } }))

    expect(setCookies).toEqual([['a=1; Path=/', 'b=2; Path=/']])
  })

  test('sends path, query and body values safely', async () => {
    const api = createApiClient<SamplePaths>({ baseUrl: `${await serve(answer(200, {}))}/` })

    await api.get('/api/v1/items/{id}', { path: { id: 'a/b?c' } })
    await api.get('/api/v1/items', { query: { page: 2, tag: ['x', 'y&z'] } })
    await api.post('/api/v1/items', { body: { name: 'กาแฟ' } })

    expect(requests.map(({ method, url }) => `${method} ${url}`)).toEqual([
      'GET /api/v1/items/a%2Fb%3Fc',
      'GET /api/v1/items?page=2&tag=x&tag=y%26z',
      'POST /api/v1/items',
    ])
    expect(requests[2]).toMatchObject({ contentType: 'application/json', body: '{"name":"กาแฟ"}' })
    for (const id of ['', '.', '..']) {
      await expect(api.get('/api/v1/items/{id}', { path: { id } })).rejects.toThrow(TypeError)
    }
    expect(requests).toHaveLength(3)
  })

  test('fetches a fresh CSRF token for every request that is not a read', async () => {
    let issued = 0
    const tokens: unknown[] = []
    const api = createApiClient<SamplePaths>({
      csrfPath: '/csrf',
      baseUrl: await serve((request, response) => {
        if (request.url !== '/csrf') tokens.push(request.headers['x-csrf-token'])
        answer(200, { token: `token-${++issued}` })(request, response)
      }),
    })

    await api.get('/api/v1/items')
    await api.post('/api/v1/items', { body: { name: 'x' } })
    await api.delete('/api/v1/items/{id}', { path: { id: '1' } })

    expect(requests.map(({ method, url }) => `${method} ${url}`)).toEqual([
      'GET /api/v1/items',
      'GET /csrf',
      'POST /api/v1/items',
      'GET /csrf',
      'DELETE /api/v1/items/1',
    ])
    expect(tokens).toEqual([undefined, 'token-2', 'token-4'])
  })

  test('does not send a mutation when no CSRF token can be read', async () => {
    const api = createApiClient<SamplePaths>({
      csrfPath: '/csrf',
      baseUrl: await serve(answer(503, { ...problem, status: 503 })),
    })

    await failure(api.post('/api/v1/items', { body: { name: 'x' } }))

    expect(requests.map(({ url }) => url)).toEqual(['/csrf'])
  })

  test('returns undefined for an empty success', async () => {
    const api = createApiClient<SamplePaths>({ baseUrl: await serve(answer(204)) })

    const result = await api.delete('/api/v1/items/{id}', { path: { id: '1' } })

    expectTypeOf(result).toEqualTypeOf<undefined>()
    expect(result).toBeUndefined()
  })

  test('rejects calls that the contract does not allow', () => {
    const api = createApiClient<SamplePaths>()
    const invalid = () => [
      // @ts-expect-error Unknown path.
      api.get('/api/v1/unknown'),
      // @ts-expect-error The path has no PUT.
      api.put('/api/v1/items', {}),
      // @ts-expect-error The path parameter is required.
      api.get('/api/v1/items/{id}'),
      // @ts-expect-error The body is required.
      api.post('/api/v1/items'),
      // @ts-expect-error The body has the wrong type.
      api.post('/api/v1/items', { body: { name: 1 } }),
      // @ts-expect-error A GET has no body.
      api.get('/api/v1/items', { body: {} }),
      // @ts-expect-error The real endpoint has no query.
      createApiClient().get('/api/v1/platform/status', { query: { page: 1 } }),
      // @ts-expect-error The real endpoint has no body.
      createApiClient().get('/api/v1/platform/status', { body: {} }),
    ]
    expect(invalid).toBeTypeOf('function')
  })
})

describe('files', () => {
  const file = new Blob(['%PDF-1.7 test'], { type: 'application/pdf' })

  test('sends a file as it is, with its own type and more time than other calls', async () => {
    const api = createApiClient<SamplePaths>({
      timeoutMs: 100,
      baseUrl: await serve((request, response) => {
        setTimeout(() => answer(200, { id: 'file-1' })(request, response), 300)
      }),
    })

    const uploaded = await api.upload('/api/v1/files', { query: { type: 'identity' }, file })

    expect(uploaded).toEqual({ id: 'file-1' })
    expect(requests).toEqual([
      {
        method: 'POST',
        url: '/api/v1/files?type=identity',
        contentType: 'application/pdf',
        body: '%PDF-1.7 test',
      },
    ])
  })

  test('sends a file with other fields as a form', async () => {
    const api = createApiClient<SamplePaths>({
      baseUrl: await serve(answer(200, { id: 'image-1' })),
    })

    const uploaded = await api.uploadForm('/api/v1/images', {
      form: { file, confirmed: true, version: 3 },
    })

    expect(uploaded).toEqual({ id: 'image-1' })
    const [request] = requests
    expect(request?.contentType).toMatch(/^multipart\/form-data; boundary=/)
    const form = await new Response(request?.body, {
      headers: { 'Content-Type': request?.contentType ?? '' },
    }).formData()
    expect([form.get('confirmed'), form.get('version')]).toEqual(['true', '3'])
    const sent = form.get('file') as File
    expect([sent.type, await sent.text()]).toEqual(['application/pdf', '%PDF-1.7 test'])
  })

  test('reads a file with the name from the server', async () => {
    const api = createApiClient<SamplePaths>({
      baseUrl: await serve((_, response) => {
        response.writeHead(200, {
          'Content-Type': 'application/pdf',
          'Content-Disposition': 'attachment; filename=evidence-1.pdf',
        })
        response.end('%PDF-1.7 test')
      }),
    })

    const { content, name } = await api.download('/api/v1/files/{id}', { path: { id: '1' } })

    expect(name).toBe('evidence-1.pdf')
    expect(await content.text()).toBe('%PDF-1.7 test')
  })

  test('reports problems like every other call', async () => {
    const api = createApiClient<SamplePaths>({
      baseUrl: await serve(answer(503, { ...problem, status: 503, code: 'files_unavailable' })),
    })

    for (const call of [
      () => api.upload('/api/v1/files', { query: { type: 'identity' }, file }),
      () => api.download('/api/v1/files/{id}', { path: { id: '1' } }),
    ]) {
      const error = await failure(call())
      expect(error).toBeInstanceOf(ProblemDetailsError)
      expect(error).toMatchObject({ code: 'files_unavailable' })
    }
  })
})

describe('failures', () => {
  test('exposes the problem and its field errors', async () => {
    const api = createApiClient({
      baseUrl: await serve(answer(400, problem, 'application/problem+json')),
    })

    const error = await failure(api.get('/api/v1/platform/status'))

    if (!(error instanceof ProblemDetailsError)) return expect.unreachable(String(error))
    expect(error).toMatchObject({ status: 400, code: 'validation_failed', traceId: '00-trace' })
    expect(error.fieldErrors.email?.[0]?.code).toBe('email_invalid')
  })

  test.each([
    ['a proxy error page', 502, '<html>Bad gateway</html>'],
    ['a success that is not JSON', 200, '<html></html>'],
  ])('reports %s as an invalid response', async (_, status, body) => {
    const api = createApiClient({ baseUrl: await serve(answer(status, body)) })

    const error = await failure(api.get('/api/v1/platform/status'))

    expect(error).toBeInstanceOf(ApiConnectionError)
    expect(error).toMatchObject({ kind: 'invalid_response', status })
  })

  test('never retries a mutation', async () => {
    const dropped = createApiClient<SamplePaths>({
      baseUrl: await serve((request) => request.socket.destroy()),
    })

    const error = await failure(dropped.post('/api/v1/items', { body: { name: 'x' } }))

    expect(error).toMatchObject({ kind: 'network' })
    expect(requests).toHaveLength(1)

    server!.close()
    requests = []
    const failing = createApiClient<SamplePaths>({
      baseUrl: await serve(answer(503, { ...problem, status: 503 })),
    })
    await failure(failing.post('/api/v1/items', { body: { name: 'x' } }))
    expect(requests).toHaveLength(1)
  })

  test('times out', async () => {
    const api = createApiClient({ baseUrl: await serve(() => {}), timeoutMs: 100 })

    expect(await failure(api.get('/api/v1/platform/status'))).toMatchObject({ kind: 'timeout' })
  })

  test('gives a cancelled caller its own reason', async () => {
    const controller = new AbortController()
    const reason = new Error('left the page')
    const api = createApiClient({ baseUrl: await serve(() => controller.abort(reason)) })

    const error = await failure(api.get('/api/v1/platform/status', { signal: controller.signal }))

    expect(error).toBe(reason)
  })
})
