import 'server-only'
import { ApiConnectionError, ProblemDetailsError, type ApiClient } from '@origin/api-client'
import type { NextRequest } from 'next/server'
import { createServerApi, pickHeaders } from './api'
import { consumerCookies, cookieHeader } from './consumer-cookies'
import { isProblemCode, type ProblemCode } from './problems'

/** The API refuses a form of another site by `Origin`, and limits attempts by the address of the visitor. */
const forwardedHeaders = ['Origin', 'X-Forwarded-For', 'User-Agent']

/**
 * Answers a form. It calls the API as the visitor, gives them the cookies that the API sets, and leads to the page that
 * `act` names, or to the one that `refused` names for a problem.
 *
 * Forms use route handlers and never server actions. Those redirect inside the page, where the browser could show
 * something private again after signing out.
 */
export async function answerForm(
  request: NextRequest,
  act: (api: ApiClient) => Promise<string>,
  refused: (problem: ProblemCode) => string,
  ownCookies: string[] = [],
): Promise<Response> {
  const setCookies = [...ownCookies]
  const api = createServerApi({
    headers: {
      ...pickHeaders(request.headers, forwardedHeaders),
      ...cookieHeader(request.cookies, consumerCookies),
    },
    onResponseHeaders: (headers) => setCookies.push(...headers.getSetCookie()),
  })
  let page: string
  try {
    page = await act(api)
  } catch (error) {
    page = refused(problemOf(error))
  }
  return seeOther(page, setCookies)
}

/** Leads to another page with a GET. The address has no host, because behind a proxy the request names another one. */
export function seeOther(path: string, setCookies: readonly string[] = []): Response {
  const headers = new Headers({ Location: path, 'Cache-Control': 'no-store' })
  for (const cookie of setCookies) headers.append('Set-Cookie', cookie)
  return new Response(null, { status: 303, headers })
}

/** Makes the browser forget the pages that it kept, for the end of a session. */
export function forgetPages(response: Response): Response {
  response.headers.set('Clear-Site-Data', '"cache"')
  return response
}

/** A field of a form as text. Empty if it is missing. */
export function textOf(form: FormData, name: string): string {
  const value = form.get(name)
  return typeof value === 'string' ? value : ''
}

function problemOf(error: unknown): ProblemCode {
  if (error instanceof ProblemDetailsError) {
    if (error.status === 401) return 'session_ended'
    const code = Object.values(error.fieldErrors)[0]?.[0]?.code ?? error.code
    if (isProblemCode(code)) return code
  } else if (!(error instanceof ApiConnectionError)) throw error
  // The visitor only reads that it did not work, so this log is the only sign of the cause.
  console.error('A form of a consumer could not be handled.', error)
  return 'failed'
}
