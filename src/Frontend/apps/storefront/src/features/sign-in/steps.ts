import type { ProblemCode } from '../../shared/problems'

/** The pages on which an email or a code is entered. `finish` is the one after returning from a new provider. */
export type Step = 'start' | 'code' | 'finish'

const paths: Record<Step, string> = {
  start: '/sign-in',
  code: '/sign-in/code',
  finish: '/sign-in/finish',
}

/** @param withProvider Whether the code page belongs to a provider that is not connected yet. */
export function stepPath(step: Step, problem?: ProblemCode, withProvider = false): string {
  const query = new URLSearchParams({
    ...(step === 'code' && withProvider && { from: 'finish' }),
    ...(problem && { problem }),
  })
  return query.size ? `${paths[step]}?${query}` : paths[step]
}

/** Where a refusal to open an account or connect a provider leads. The provider still waits unless it was the cause. */
export const refusedProvider = (problem: ProblemCode) =>
  stepPath(
    ['provider_attempt_ended', 'provider_taken', 'sign_in_not_fresh', 'session_ended'].includes(
      problem,
    )
      ? 'start'
      : 'finish',
    problem,
  )
