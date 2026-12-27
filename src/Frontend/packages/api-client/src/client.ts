import type { paths as ApiPaths } from './generated/schema'
import { ApiConnectionError, isApiProblem, ProblemDetailsError } from './errors'

export const DEFAULT_TIMEOUT_MS = 15_000

type Method = 'get' | 'post' | 'put' | 'patch' | 'delete'
type PathsWith<Paths, M extends Method> = {
  [Path in keyof Paths]: Paths[Path] extends { [Key in M]: object } ? Path : never
}[keyof Paths] &
  string
type Operation<Paths, Path extends keyof Paths, M extends Method> = Paths[Path] extends {
  [Key in M]: infer Op
}
  ? Op
  : never

type JsonContent<T> = T extends { content: { 'application/json': infer Body } } ? Body : undefined
type Success<Op> = Op extends { responses: infer Responses }
  ? {
      [Status in keyof Responses & (200 | 201 | 202 | 204)]: JsonContent<Responses[Status]>
    }[keyof Responses & (200 | 201 | 202 | 204)]
  : never

/** Requires a property only when the contract requires it, and forbids it when the contract has none. */
type Input<Name extends string, Value> = [Value] extends [undefined]
  ? { [Key in Name]?: undefined }
  : undefined extends Value
    ? { [Key in Name]?: Value }
    : { [Key in Name]: Value }
type PathInput<Op> = Op extends { parameters: { path: infer Value } } ? Value : undefined
type QueryInput<Op> = Op extends { parameters: { query?: infer Value } }
  ? Op extends { parameters: { query: unknown } }
    ? Value
    : Value | undefined
  : undefined
type BodyInput<Op> = Op extends { requestBody?: never }
  ? undefined
  : Op extends { requestBody: { content: { 'application/json': infer Value } } }
    ? Value
    : Op extends { requestBody?: { content: { 'application/json': infer Value } } }
      ? Value | undefined
      : undefined

export type RequestOptions<Op> = Input<'path', PathInput<Op>> &
  Input<'query', QueryInput<Op>> &
  Input<'body', BodyInput<Op>> & { signal?: AbortSignal; timeoutMs?: number }

/** Lets callers leave out the options when nothing in them is required. */
type OptionalArgument<Options> = object extends Options ? [options?: Options] : [options: Options]

type Call<Paths, M extends Method> = <Path extends PathsWith<Paths, M>>(
  path: Path,
  ...args: OptionalArgument<RequestOptions<Operation<Paths, Path, M>>>
) => Promise<Success<Operation<Paths, Path, M>>>

export type ApiClient<Paths = ApiPaths> = { readonly [M in Method]: Call<Paths, M> }

export interface ApiClientOptions {
  /** Origin of the API, for server-side callers. Browsers leave it out and use their own origin. */
  baseUrl?: string
  timeoutMs?: number
  fetch?: typeof globalThis.fetch
  /**
   * Where to read a CSRF token from, for APIs that need one. Every request that is not a GET first fetches a fresh
   * token and sends it as a header, so a token from before a sign-in step is never reused.
   */
  csrfPath?: string
}

interface UntypedOptions {
  path?: Record<string, string | number | boolean>
  query?: Record<string, unknown>
  body?: unknown
  signal?: AbortSignal
  timeoutMs?: number
}

/**
 * Creates a client typed by the OpenAPI contract. It never retries: repeating a mutation could apply it twice,
 * and callers such as TanStack Query already retry reads.
 */
export function createApiClient<Paths = ApiPaths>(config: ApiClientOptions = {}): ApiClient<Paths> {
  const call =
    (method: Method) =>
    (path: string, options: UntypedOptions = {}) =>
      send(config, method, path, options)

  return {
    get: call('get'),
    post: call('post'),
    put: call('put'),
    patch: call('patch'),
    delete: call('delete'),
  } as ApiClient<Paths>
}

async function send(
  config: ApiClientOptions,
  method: Method,
  path: string,
  options: UntypedOptions,
): Promise<unknown> {
  const url = (config.baseUrl ?? '').replace(/\/$/, '') + buildPath(path, options)
  const timeout = AbortSignal.timeout(options.timeoutMs ?? config.timeoutMs ?? DEFAULT_TIMEOUT_MS)
  const headers: Record<string, string> = { Accept: 'application/json, application/problem+json' }
  if (options.body !== undefined) headers['Content-Type'] = 'application/json'
  // If no token can be read, the request is not sent.
  if (config.csrfPath && method !== 'get') {
    const { signal, timeoutMs } = options
    const answer = await send(config, 'get', config.csrfPath, { signal, timeoutMs })
    headers['X-CSRF-Token'] = (answer as { token: string }).token
  }

  let response: Response
  let text: string
  try {
    response = await (config.fetch ?? globalThis.fetch)(url, {
      method: method.toUpperCase(),
      headers,
      body: options.body === undefined ? undefined : JSON.stringify(options.body),
      signal: options.signal ? AbortSignal.any([options.signal, timeout]) : timeout,
      cache: 'no-store',
    })
    text = await response.text()
  } catch (error) {
    // A caller that cancels gets its own reason back, so it can tell this apart from a failure.
    if (options.signal?.aborted) throw options.signal.reason
    throw new ApiConnectionError(timeout.aborted ? 'timeout' : 'network', { cause: error })
  }

  let body: unknown
  try {
    body = text ? JSON.parse(text) : undefined
  } catch (error) {
    throw new ApiConnectionError('invalid_response', { status: response.status, cause: error })
  }

  if (response.ok) return body
  if (isApiProblem(body)) throw new ProblemDetailsError(body)
  throw new ApiConnectionError('invalid_response', { status: response.status })
}

function buildPath(template: string, { path = {}, query = {} }: UntypedOptions): string {
  const pathname = template.replace(/\{(\w+)\}/g, (_, name: string) => {
    const value = String(path[name] ?? '')
    // URLs collapse dot segments, which would send the request to a different endpoint.
    if (value === '' || value === '.' || value === '..') {
      throw new TypeError(`Path parameter "${name}" is not valid.`)
    }
    return encodeURIComponent(value)
  })

  const search = new URLSearchParams()
  for (const [name, value] of Object.entries(query)) {
    for (const item of Array.isArray(value) ? value : [value]) {
      if (item !== undefined && item !== null) search.append(name, String(item))
    }
  }
  return search.size ? `${pathname}?${search}` : pathname
}
