import type { NextRequest } from 'next/server'
import { refusedAt } from '../../../shared/account-pages'
import { answerForm, textOf } from '../../../shared/consumer-actions'

export async function POST(request: NextRequest) {
  const form = await request.formData()
  return answerForm(
    request,
    async (api) => {
      await api.delete('/api/v1/consumer/providers/{provider}', {
        path: { provider: textOf(form, 'provider') },
      })
      return '/account?done=disconnected'
    },
    refusedAt('/account'),
  )
}
