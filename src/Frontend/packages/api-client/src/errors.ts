import type { components } from './generated/schema'

export type ApiProblem = components['schemas']['ApiProblem']
export type FieldError = components['schemas']['FieldError']

/** The API answered with an RFC 9457 problem. Branch on `code`, which is stable. */
export class ProblemDetailsError extends Error {
  readonly problem: ApiProblem

  constructor(problem: ApiProblem) {
    super(problem.title)
    this.name = 'ProblemDetailsError'
    this.problem = problem
  }

  get status(): number {
    return this.problem.status
  }

  get code(): string {
    return this.problem.code
  }

  get traceId(): string {
    return this.problem.traceId
  }

  /** Validation failures by camelCase field path. An empty path means the whole request. */
  get fieldErrors(): Readonly<Record<string, readonly FieldError[]>> {
    return this.problem.errors ?? {}
  }
}

export type ApiConnectionErrorKind = 'network' | 'timeout' | 'invalid_response'

/** No usable answer arrived from the API. A mutation may still have been applied. */
export class ApiConnectionError extends Error {
  readonly kind: ApiConnectionErrorKind
  /** Set when something answered, but not in the API's format. */
  readonly status: number | undefined

  constructor(kind: ApiConnectionErrorKind, options: { status?: number; cause?: unknown } = {}) {
    super(`API request failed: ${kind}`, { cause: options.cause })
    this.name = 'ApiConnectionError'
    this.kind = kind
    this.status = options.status
  }
}

/** True when repeating a read soon could work. Never use it to repeat a mutation, which may have been applied. */
export function isTransientError(error: unknown): boolean {
  if (error instanceof ApiConnectionError && error.kind === 'network') return true
  return (
    (error instanceof ApiConnectionError || error instanceof ProblemDetailsError) &&
    [429, 502, 503, 504].includes(error.status ?? 0)
  )
}

export function isApiProblem(value: unknown): value is ApiProblem {
  if (typeof value !== 'object' || value === null) return false
  const problem = value as Partial<Record<keyof ApiProblem, unknown>>
  return (
    typeof problem.type === 'string' &&
    typeof problem.title === 'string' &&
    typeof problem.status === 'number' &&
    typeof problem.code === 'string' &&
    typeof problem.traceId === 'string' &&
    (problem.errors == null || isFieldErrors(problem.errors))
  )
}

const isFieldErrors = (value: unknown): boolean =>
  typeof value === 'object' &&
  value !== null &&
  Object.values(value).every(
    (errors) =>
      Array.isArray(errors) &&
      errors.every(
        (error: Partial<FieldError> | null) =>
          typeof error?.code === 'string' && typeof error.message === 'string',
      ),
  )
