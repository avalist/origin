import type { NextRequest } from 'next/server'
import { returnCookie, returnPath } from '../../../features/sign-in/return-path'
import { seeOther } from '../../../shared/consumer-actions'
import { deleteCookie } from '../../../shared/consumer-cookies'

/** The end of every way to sign in. It leads back to the page from which the consumer came. */
export const GET = (request: NextRequest) =>
  seeOther(returnPath(request.cookies.get(returnCookie)?.value) ?? '/', [
    deleteCookie(returnCookie),
  ])
