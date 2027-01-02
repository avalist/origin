import type { NextRequest } from 'next/server'
import { keepReturnPath } from '../../../../features/sign-in/return-path'
import { stepPath } from '../../../../features/sign-in/steps'
import { answerForm, textOf } from '../../../../shared/consumer-actions'

/** Sends a code to an email, from any page that asks for one. */
export async function POST(request: NextRequest) {
  const form = await request.formData()
  const withProvider = form.has('withProvider')
  const step = form.has('again') ? 'code' : withProvider ? 'finish' : 'start'
  return answerForm(
    request,
    async (api) => {
      await api.post('/api/v1/consumer/sign-in/code', {
        body: { email: textOf(form, 'email'), withProvider },
      })
      return stepPath('code', undefined, withProvider)
    },
    (problem) =>
      stepPath(problem === 'provider_attempt_ended' ? 'start' : step, problem, withProvider),
    form.has('return') ? [keepReturnPath(textOf(form, 'return'))] : [],
  )
}
