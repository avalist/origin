import { uuidPattern } from './content-rules'
import { brandHeader, isServiceKey, keyHeader } from './service-key'

/** Holds the largest valid content, even if every character is escaped. */
const maxBodyBytes = 512 * 1024
const collection = '/api/storefront-contents'
const uuid = '[0-9a-f-]{36}'

/** The names in the log. */
export type Operation =
  'content.find' | 'content.create' | 'content.update' | 'versions.find' | 'version.read'

type Rule = {
  operation: Operation
  method: string
  path: RegExp
  /** What the caller must send, and nothing else. All are UUIDs. */
  query?: string[]
  /** What Payload gets instead of the caller's query. */
  options: (brand: string, query: URLSearchParams) => Record<string, string>
  body?: boolean
}

const rules: Rule[] = [
  {
    operation: 'content.find',
    method: 'GET',
    path: new RegExp(`^${collection}$`),
    options: (brand) => ({ 'where[brandId][equals]': brand, draft: 'true', limit: '1' }),
  },
  {
    operation: 'content.create',
    method: 'POST',
    path: new RegExp(`^${collection}$`),
    options: () => ({ draft: 'true' }),
    body: true,
  },
  {
    operation: 'content.update',
    method: 'PATCH',
    path: new RegExp(`^${collection}/${uuid}$`),
    options: () => ({ draft: 'true' }),
    body: true,
  },
  {
    // A slow save can leave two versions with one save ID. The caller takes the oldest that matches.
    operation: 'versions.find',
    method: 'GET',
    path: new RegExp(`^${collection}/versions$`),
    query: ['documentId', 'saveId'],
    options: (_, query) => ({
      'where[parent][equals]': query.get('documentId') ?? '',
      'where[version.saveId][equals]': query.get('saveId') ?? '',
      sort: 'createdAt',
      limit: '10',
    }),
  },
  {
    operation: 'version.read',
    method: 'GET',
    path: new RegExp(`^${collection}/versions/${uuid}$`),
    options: () => ({}),
  },
]

export type Passed = { operation: Operation; request: Request }
export type Refused = { operation?: Operation; status: number; message: string }

/**
 * Decides whether a request may reach Payload, which answers many routes without a key. What passes is a new request
 * with only the parts checked here, so no other header, cookie or query option gets through.
 */
export async function check(request: Request): Promise<Passed | Refused> {
  const key = request.headers.get(keyHeader)
  if (!key || !isServiceKey(key)) return { status: 401, message: 'A valid key is required.' }

  const brand = request.headers.get(brandHeader)
  if (!brand || !uuidPattern.test(brand)) return { status: 400, message: 'A brand is required.' }

  const { pathname, searchParams } = new URL(request.url)
  const rule = rules.find(({ method, path }) => method === request.method && path.test(pathname))
  if (!rule) return { status: 404, message: 'This operation does not exist.' }

  const { operation, query = [] } = rule
  const sent = [...searchParams.keys()]
  if (
    sent.length !== query.length ||
    !query.every((name) => uuidPattern.test(searchParams.get(name) ?? ''))
  )
    return { operation, status: 400, message: 'The query is not valid.' }

  const headers = new Headers({ [keyHeader]: key, [brandHeader]: brand })
  let body: string | undefined
  if (rule.body) {
    if (!/^application\/json(;|$)/i.test(request.headers.get('content-type') ?? ''))
      return { operation, status: 415, message: 'JSON is required.' }
    body = await readBody(request)
    if (body === undefined) return { operation, status: 413, message: 'The content is too large.' }
    if (!isJsonObject(body)) return { operation, status: 400, message: 'The JSON is not valid.' }
    headers.set('content-type', 'application/json')
  }

  const options = new URLSearchParams({ depth: '0', ...rule.options(brand, searchParams) })
  return {
    operation,
    request: new Request(`http://cms${pathname}?${options}`, {
      method: rule.method,
      headers,
      body,
    }),
  }
}

/** Stops reading at the limit, whatever length the caller announced. */
async function readBody(request: Request): Promise<string | undefined> {
  const chunks: Uint8Array[] = []
  let size = 0
  for await (const chunk of request.body ?? []) {
    size += chunk.byteLength
    if (size > maxBodyBytes) return undefined
    chunks.push(chunk)
  }
  return Buffer.concat(chunks).toString('utf8')
}

function isJsonObject(text: string) {
  try {
    const value: unknown = JSON.parse(text)
    return typeof value === 'object' && value !== null && !Array.isArray(value)
  } catch {
    return false
  }
}
