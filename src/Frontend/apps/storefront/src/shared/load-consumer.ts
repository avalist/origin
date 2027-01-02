import 'server-only'
import { ProblemDetailsError } from '@origin/api-client'
import { getConsumerApi } from './api'

/** What this browser can do to sign in, and the code and provider that it waits for. */
export const loadSignIn = async () => (await getConsumerApi()).get('/api/v1/consumer/sign-in')

/** The account that is signed in, or null for a guest. */
export async function findSession() {
  try {
    return await (await getConsumerApi()).get('/api/v1/consumer/session')
  } catch (error) {
    if (error instanceof ProblemDetailsError && error.status === 401) return null
    throw error
  }
}
