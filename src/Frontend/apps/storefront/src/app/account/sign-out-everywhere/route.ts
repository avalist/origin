import type { NextRequest } from 'next/server'
import { refusedAt } from '../../../shared/account-pages'
import { answerForm, forgetPages } from '../../../shared/consumer-actions'

/** If the session of this browser ended earlier, the others still work. So it then leads to signing in again. */
export const POST = async (request: NextRequest) =>
  forgetPages(
    await answerForm(
      request,
      async (api) => {
        await api.post('/api/v1/consumer/sign-out-everywhere')
        return '/'
      },
      refusedAt('/account'),
    ),
  )
