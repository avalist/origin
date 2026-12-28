import { expect, test } from 'vitest'
import { ApiConnectionError, isTransientError, ProblemDetailsError } from '../src'

const problem = (status: number) =>
  new ProblemDetailsError({ type: 'about:blank', title: '', status, code: 'x', traceId: 'x' })

test.each([
  ['a dropped connection', new ApiConnectionError('network'), true],
  ['an unavailable API', problem(503), true],
  ['a timeout, which already took long enough', new ApiConnectionError('timeout'), false],
])('%s', (_, error, expected) => {
  expect(isTransientError(error)).toBe(expected)
})
