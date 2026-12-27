import 'server-only'
import { createApiClient } from '@origin/api-client'
import { connection } from 'next/server'

/**
 * The API client for one request. Waiting for the request keeps API data out of the build and out of every cache,
 * and API_HTTP stays on the server.
 */
export async function getApi() {
  await connection()
  return createApiClient({
    baseUrl: process.env.API_HTTP ?? 'http://localhost:5018',
    // The visitor sees nothing until the page is ready, so a slow API must not hold it for long.
    timeoutMs: 3_000,
  })
}
