import type { NextRequest } from 'next/server'
import { refusedProvider } from '../../../../features/sign-in/steps'
import { answerForm, textOf } from '../../../../shared/consumer-actions'

/** Opens an account for the provider with which the visitor came back. */
export async function POST(request: NextRequest) {
  const form = await request.formData()
  return answerForm(
    request,
    async (api) => {
      await api.post('/api/v1/consumer/accounts', {
        body: { withoutEmail: textOf(form, 'withoutEmail') === '1' },
      })
      return '/sign-in/done'
    },
    refusedProvider,
  )
}
