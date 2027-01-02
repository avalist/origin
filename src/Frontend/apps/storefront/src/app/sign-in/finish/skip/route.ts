import { seeOther } from '../../../../shared/consumer-actions'
import { deleteCookie, providerCookie } from '../../../../shared/consumer-cookies'

/** Forgets the provider with which the consumer came back. Only its cookie holds it. */
export const POST = () => seeOther('/sign-in/done', [deleteCookie(providerCookie)])
