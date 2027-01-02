import type { NextRequest } from 'next/server'
import { stepPath } from '../../../../features/sign-in/steps'
import { answerForm, textOf } from '../../../../shared/consumer-actions'

export async function POST(request: NextRequest) {
  const form = await request.formData()
  return answerForm(
    request,
    async (api) => {
      const { canConnect } = await api.post('/api/v1/consumer/sign-in/verify', {
        body: { code: textOf(form, 'code').replace(/\s/g, '') },
      })
      return canConnect ? stepPath('finish') : '/sign-in/done'
    },
    // A correct code is used up, also if no account can be opened now.
    (problem) =>
      stepPath(
        problem === 'activity_unavailable' ? 'start' : 'code',
        problem,
        form.has('withProvider') ? 'finish' : undefined,
      ),
  )
}
