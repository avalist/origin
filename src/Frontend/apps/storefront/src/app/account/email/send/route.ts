import type { NextRequest } from 'next/server'
import { stepPath } from '../../../../features/sign-in/steps'
import { refusedAt } from '../../../../shared/account-pages'
import { answerForm, textOf } from '../../../../shared/consumer-actions'

/** Sends a code to the email that the account shall have. */
export async function POST(request: NextRequest) {
  const form = await request.formData()
  return answerForm(
    request,
    async (api) => {
      await api.post('/api/v1/consumer/email/code', { body: { email: textOf(form, 'email') } })
      return stepPath('code', undefined, 'email')
    },
    refusedAt('/account/email'),
  )
}
