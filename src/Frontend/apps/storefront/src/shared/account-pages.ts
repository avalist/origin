import type { ProblemCode } from './problems'

/** The pages that only a signed-in consumer sees. */
const pages = [
  '/account',
  '/account/email',
  '/account/delete',
  '/favorites',
  '/following',
  '/following/brands',
] as const

export type AccountPage = (typeof pages)[number]

export const isAccountPage = (path: unknown): path is AccountPage =>
  (pages as readonly unknown[]).includes(path)

/** The sign-in page, which leads back to the page. */
export const signInFrom = (page: AccountPage, problem?: ProblemCode) =>
  `/sign-in?${new URLSearchParams({ from: page, ...(problem && { problem }) })}`

/** Where a refused change of the account leads. */
export const refusedAt = (page: AccountPage) => (problem: ProblemCode) => {
  if (problem === 'session_ended') return signInFrom(page, problem)
  // The page itself says so and leads to signing in again.
  return problem === 'sign_in_not_fresh' ? page : `${page}?problem=${problem}`
}
