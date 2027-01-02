import 'server-only'
import { createApiClient, type ApiClientOptions } from '@origin/api-client'
import { cookies, headers } from 'next/headers'
import { connection } from 'next/server'
import { consumerCookies, cookieHeader, sessionCookie } from './consumer-cookies'

/** The API tells people from bots and prefetches by these. */
const forwardedHeaders = ['User-Agent', 'Sec-Purpose', 'Purpose', 'X-Purpose', 'X-Moz']

/**
 * The API client for one request. Waiting for the request keeps API data out of the build and out of every cache,
 * and API_HTTP stays on the server. Apart from the headers above, it passes on only the session of a consumer, so that
 * the API counts the view as theirs.
 *
 * @param isAhead Whether the visitor does not see what is read, so that the API does not count it as a view.
 */
export const getApi = async ({ isAhead = false } = {}) =>
  createPageApi([sessionCookie], isAhead ? { 'Sec-Purpose': 'prefetch' } : {})

/** The API client for the pages about signing in and the account. */
export const getConsumerApi = () => createPageApi(consumerCookies)

/** The API client for a caller on the server. `getApi` and `getConsumerApi` are the ones for a page. */
export const createServerApi = (options: ApiClientOptions) =>
  createApiClient({ baseUrl: process.env.API_HTTP ?? 'http://localhost:5018', ...options })

async function createPageApi(
  cookieNames: readonly string[],
  extraHeaders: Record<string, string> = {},
) {
  await connection()
  const visitor = await headers()
  return createServerApi({
    // The visitor sees nothing until the page is ready, so a slow API must not hold it for long.
    timeoutMs: 3_000,
    headers: {
      ...pickHeaders(visitor, forwardedHeaders),
      ...cookieHeader(await cookies(), cookieNames),
      ...extraHeaders,
    },
  })
}

/** The named headers that the visitor sent. */
export const pickHeaders = (from: Pick<Headers, 'get'>, names: readonly string[]) =>
  Object.fromEntries(
    names.flatMap((name) => {
      const value = from.get(name)
      return value ? [[name, value]] : []
    }),
  )
