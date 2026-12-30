import { createHash, timingSafeEqual } from 'node:crypto'

export const keyHeader = 'x-cms-key'
export const brandHeader = 'x-cms-brand'

/** Accepts the current key and, while keys are being replaced, the next one. */
export function isServiceKey(value: string | null): boolean {
  if (!value) return false
  const given = hash(value)
  // Compares with both every time, so the duration does not tell which one matched.
  return [process.env.CMS_KEY, process.env.CMS_KEY_NEXT]
    .map((key) => Boolean(key) && timingSafeEqual(given, hash(key ?? '')))
    .includes(true)
}

/** Equal lengths, which the comparison needs. */
const hash = (value: string) => createHash('sha256').update(value).digest()
