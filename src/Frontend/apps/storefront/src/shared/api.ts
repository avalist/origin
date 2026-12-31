import 'server-only'
import { createApiClient } from '@origin/api-client'
import { headers } from 'next/headers'
import { connection } from 'next/server'

/** The API tells people from bots and prefetches by these. Nothing else of the visitor is passed on. */
const forwardedHeaders = ['User-Agent', 'Sec-Purpose', 'Purpose', 'X-Purpose', 'X-Moz']

/**
 * The API client for one request. Waiting for the request keeps API data out of the build and out of every cache,
 * and API_HTTP stays on the server.
 */
export async function getApi() {
  await connection()
  const visitor = await headers()
  return createApiClient({
    baseUrl: process.env.API_HTTP ?? 'http://localhost:5018',
    // The visitor sees nothing until the page is ready, so a slow API must not hold it for long.
    timeoutMs: 3_000,
    headers: Object.fromEntries(
      forwardedHeaders.flatMap((name) => {
        const value = visitor.get(name)
        return value ? [[name, value]] : []
      }),
    ),
  })
}
