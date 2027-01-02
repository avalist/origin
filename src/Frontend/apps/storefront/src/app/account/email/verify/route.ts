import type { NextRequest } from 'next/server'
import { stepPath } from '../../../../features/sign-in/steps'
import { refusedAt } from '../../../../shared/account-pages'
import { answerForm, textOf } from '../../../../shared/consumer-actions'

export async function POST(request: NextRequest) {
  const form = await request.formData()
  return answerForm(
    request,
    async (api) => {
      await api.post('/api/v1/consumer/email/verify', {
        body: { code: textOf(form, 'code').replace(/\s/g, '') },
      })
      return '/account?done=email'
    },
    (problem) =>
      ['session_ended', 'sign_in_not_fresh', 'activity_unavailable'].includes(problem)
        ? refusedAt('/account/email')(problem)
        : stepPath('code', problem, 'email'),
  )
}
