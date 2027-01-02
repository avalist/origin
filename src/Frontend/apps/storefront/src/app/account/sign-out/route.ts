import type { NextRequest } from 'next/server'
import { answerForm } from '../../../shared/consumer-actions'
import { deleteCookie, sessionCookie } from '../../../shared/consumer-cookies'

export async function POST(request: NextRequest) {
  const response = await answerForm(
    request,
    async (api) => {
      await api.post('/api/v1/consumer/sign-out')
      return '/'
    },
    (problem) => (problem === 'session_ended' ? '/' : `/sign-in?problem=${problem}`),
  )
  // A session that ended earlier leaves its cookie behind.
  if (response.headers.get('Location') === '/')
    response.headers.append('Set-Cookie', deleteCookie(sessionCookie))
  response.headers.set('Clear-Site-Data', '"cache"')
  return response
}
