import { expect, test } from 'vitest'
import { ApiConnectionError, isTransientError, ProblemDetailsError } from '../src'

const problem = (status: number) =>
  new ProblemDetailsError({ type: 'about:blank', title: '', status, code: 'x', traceId: 'x' })

test.each([
  ['a dropped connection', new ApiConnectionError('network'), true],
  ['a gateway failure', new ApiConnectionError('invalid_response', { status: 502 }), true],
  ['rate limiting', problem(429), true],
  ['an unavailable API', problem(503), true],
  ['a timeout, which already took long enough', new ApiConnectionError('timeout'), false],
  ['a proxy failure', new ApiConnectionError('invalid_response', { status: 500 }), false],
  ['an unexpected API failure', problem(500), false],
  ['a validation failure', problem(400), false],
  ['any other error', new Error('x'), false],
])('%s', (_, error, expected) => {
  expect(isTransientError(error)).toBe(expected)
})
