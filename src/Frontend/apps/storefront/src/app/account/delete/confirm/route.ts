import type { NextRequest } from 'next/server'
import { returnCookie } from '../../../../features/sign-in/return-path'
import { refusedAt } from '../../../../shared/account-pages'
import { answerForm, forgetPages, seeOther } from '../../../../shared/consumer-actions'
import { deleteCookie } from '../../../../shared/consumer-cookies'

export async function POST(request: NextRequest) {
  const refused = refusedAt('/account/delete')
  // The browser asks for the tick too, but not every one does.
  if (!(await request.formData()).has('confirmed')) return seeOther(refused('not_confirmed'))
  return forgetPages(
    await answerForm(
      request,
      async (api) => {
        await api.delete('/api/v1/consumer/account')
        return '/account/delete?done=1'
      },
      refused,
      [deleteCookie(returnCookie)],
    ),
  )
}
