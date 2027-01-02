import { isAccountPage } from '../../shared/account-pages'
import { setCookie } from '../../shared/consumer-cookies'

/** Where the visitor came from. It waits in a cookie, because an address can hold what somebody searched for. */
export const returnCookie = '__Host-origin-return'

const lifetimeSeconds = 30 * 60
/** A browser drops a cookie that is much longer. */
const maxLength = 2_000
const origin = () => new URL(process.env.STOREFRONT_ORIGIN ?? 'http://localhost:3000').origin

/** A page of the storefront to which signing in can lead back, or null for any other address. */
export function returnPath(path: string | null | undefined): string | null {
  if (!path?.startsWith('/') || path.includes('\\') || !URL.canParse(path, origin())) return null
  // A browser reads an address in this way too: without tabs and line breaks, and with its dots resolved.
  const url = new URL(path, origin())
  const clean = url.pathname + url.search
  const isPage = !clean.startsWith('//') && !/^\/(sign-in|api)(\/|$)/i.test(url.pathname)
  return url.origin === origin() && isPage && clean.length <= maxLength ? clean : null
}

/**
 * The page to return to for a visitor who opens the sign-in page.
 *
 * @param kept What the cookie holds. It counts while the visitor is still signing in, such as after a wrong email or
 * after cancelling at a provider.
 * @param from The page of the account that led here. A redirect keeps the earlier `Referer`, so that cannot name it.
 */
export function pageBefore(
  referer: string | null,
  kept: string | undefined,
  hasProblem: boolean,
  from?: unknown,
): string {
  if (isAccountPage(from)) return from
  const url = referer && URL.canParse(referer) ? new URL(referer) : null
  const isOwnPage = url?.origin === origin()
  const isSigningIn = hasProblem || (isOwnPage && /^\/sign-in(\/|$)/.test(url.pathname))
  const path = isSigningIn ? kept : isOwnPage ? url.pathname + url.search : null
  return returnPath(path) ?? '/'
}

export const keepReturnPath = (path: string) =>
  setCookie(returnCookie, returnPath(path) ?? '/', lifetimeSeconds)
