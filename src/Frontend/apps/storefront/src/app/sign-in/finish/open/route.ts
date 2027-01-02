import type { NextRequest } from 'next/server'
import { refusedProvider } from '../../../../features/sign-in/steps'
import { answerForm } from '../../../../shared/consumer-actions'

/** Opens an account for the provider with which the visitor came back. */
export const POST = (request: NextRequest) =>
  answerForm(
    request,
    async (api) => {
      await api.post('/api/v1/consumer/accounts')
      return '/sign-in/done'
    },
    refusedProvider,
  )
