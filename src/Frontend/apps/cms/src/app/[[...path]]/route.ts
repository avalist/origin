import { handleEndpoints } from 'payload'
import { getCms } from '../../cms'
import { check } from '../../gate'
import { describeError, writeLine } from '../../log'

/** Every path and method ends here, so nothing of Payload can be reached beside the gate. */
async function handle(request: Request) {
  if (request.method === 'GET' && new URL(request.url).pathname === '/health') return health()

  const start = performance.now()
  const checked = await check(request)
  const response =
    'request' in checked
      ? await callPayload(checked.request)
      : reply(checked.status, { message: checked.message })
  writeLine({
    source: 'cms',
    traceId: readTraceId(request),
    operation: checked.operation ?? 'refused',
    status: response.status,
    durationMs: Math.round(performance.now() - start),
  })
  return response
}

export {
  handle as DELETE,
  handle as GET,
  handle as HEAD,
  handle as OPTIONS,
  handle as PATCH,
  handle as POST,
  handle as PUT,
}

async function callPayload(request: Request) {
  try {
    const { config } = await getCms()
    const { status, body } = await handleEndpoints({ config, request })
    return new Response(body, { status, headers })
  } catch (error) {
    writeLine({ source: 'cms', ...describeError(error) })
    return reply(503, { message: 'The CMS is not available.' })
  }
}

/** Says only whether the CMS can answer, because it needs no key. */
async function health() {
  try {
    const { pool } = await getCms()
    await pool.query('SELECT 1')
    return reply(200, { status: 'ok' })
  } catch {
    return reply(503, { status: 'unavailable' })
  }
}

const headers = { 'content-type': 'application/json', 'cache-control': 'no-store' }

const reply = (status: number, body: object) =>
  new Response(JSON.stringify(body), { status, headers })

const readTraceId = (request: Request) =>
  /^00-([0-9a-f]{32})-[0-9a-f]{16}-[0-9a-f]{2}$/.exec(request.headers.get('traceparent') ?? '')?.[1]
