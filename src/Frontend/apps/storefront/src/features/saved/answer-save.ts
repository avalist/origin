import 'server-only'
import type { ApiClient } from '@origin/api-client'
import type { NextRequest } from 'next/server'
import { answerForm, textOf } from '../../shared/consumer-actions'
import type { ProblemCode } from '../../shared/problems'
import { keepReturnPath, returnPath } from '../../shared/return-path'

/** Answers a form of `SaveForm`, and leads back to the page on which it stands. */
export async function answerSave(
  request: NextRequest,
  change: (api: ApiClient, id: string) => Promise<unknown>,
): Promise<Response> {
  const form = await request.formData()
  const page = returnPath(textOf(form, 'return')) ?? '/'
  let hasEnded = false
  const response = await answerForm(
    request,
    async (api) => {
      await change(api, textOf(form, 'id'))
      return page
    },
    (problem) => {
      hasEnded = problem === 'session_ended'
      return hasEnded
        ? '/sign-in?problem=session_ended'
        : withProblem(page, problem === 'activity_unavailable' ? 'saving_paused' : problem)
    },
  )
  // Signing in leads back to the page, and the consumer presses the button again there.
  if (hasEnded) response.headers.append('Set-Cookie', keepReturnPath(page))
  return response
}

function withProblem(page: string, problem: ProblemCode): string {
  const [path, query] = page.split('?')
  const params = new URLSearchParams(query)
  params.set('problem', problem)
  return `${path}?${params}`
}
