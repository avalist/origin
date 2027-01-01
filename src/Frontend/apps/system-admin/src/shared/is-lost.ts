import { ProblemDetailsError } from '@origin/api-client'

/** True when the server no longer shows this to the operator, so what was read before must leave the screen. */
export const isLost = (error: Error | null) =>
  error instanceof ProblemDetailsError && (error.status === 403 || error.status === 404)
