import 'server-only'
import { ProblemDetailsError } from '@origin/api-client'
import { redirect } from 'next/navigation'
import { signInFrom, type AccountPage } from './account-pages'
import { getConsumerApi } from './api'
import { isProblemCode } from './problems'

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

/** The account that is signed in. A guest is led to signing in, and from there back to the page. */
export const requireSession = async (page: AccountPage, problem: unknown) =>
  (await findSession()) ?? redirect(signInFrom(page, isProblemCode(problem) ? problem : undefined))
