import type { NextRequest } from 'next/server'
import { isProvider } from '../../../features/sign-in/providers'
import { keepReturnPath } from '../../../features/sign-in/return-path'
import { seeOther, textOf } from '../../../shared/consumer-actions'

/** Keeps the page to return to, then leads to the provider. */
export async function POST(request: NextRequest) {
  const form = await request.formData()
  const provider = textOf(form, 'provider')
  if (!isProvider(provider)) return seeOther('/sign-in?problem=provider_failed')
  return seeOther(`/api/v1/consumer/providers/${provider}/start`, [
    keepReturnPath(textOf(form, 'return')),
  ])
}
