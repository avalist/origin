import type { NextRequest } from 'next/server'
import { refusedProvider } from '../../../../features/sign-in/steps'
import { answerForm } from '../../../../shared/consumer-actions'

/** Connects the provider with which the consumer came back to the account that is signed in. */
export const POST = (request: NextRequest) =>
  answerForm(
    request,
    async (api) => {
      await api.post('/api/v1/consumer/providers')
      return '/sign-in/done'
    },
    refusedProvider,
  )
