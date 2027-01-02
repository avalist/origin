/** The API sets these three. */
export const sessionCookie = '__Host-origin-consumer'
export const providerCookie = '__Host-origin-provider'
export const consumerCookies = [sessionCookie, '__Host-origin-code', providerCookie]

/** The `Cookie` header with only the named cookies. On one host, those of the portals arrive here too. */
export function cookieHeader(
  sent: { get: (name: string) => { value: string } | undefined },
  names: readonly string[],
): Record<string, string> {
  const pairs = names.flatMap((name) => {
    const value = sent.get(name)?.value
    return value ? [`${name}=${encodeURIComponent(value)}`] : []
  })
  return pairs.length ? { Cookie: pairs.join('; ') } : {}
}

/** A `Set-Cookie` header with the protection that all our cookies have. */
export const setCookie = (name: string, value: string, maxAgeSeconds: number) =>
  `${name}=${encodeURIComponent(value)}; Path=/; Max-Age=${maxAgeSeconds}; HttpOnly; Secure; SameSite=Lax`

export const deleteCookie = (name: string) => setCookie(name, '', 0)
