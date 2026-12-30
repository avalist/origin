const minLength = 32

/** Ends the process if a setting is missing or too short. Names the setting and never prints its value. */
export function stopIfInvalid() {
  const invalid = findInvalidSettings()
  if (!invalid.length) return
  console.error(`The CMS cannot start. Set at least 32 characters for: ${invalid.join(', ')}.`)
  process.exit(1)
}

function findInvalidSettings(): string[] {
  const { CMS_KEY, CMS_KEY_NEXT, PAYLOAD_SECRET } = process.env
  const invalid = []
  if ((CMS_KEY ?? '').length < minLength) invalid.push('CMS_KEY')
  if (CMS_KEY_NEXT && CMS_KEY_NEXT.length < minLength) invalid.push('CMS_KEY_NEXT')
  if ((PAYLOAD_SECRET ?? '').length < minLength) invalid.push('PAYLOAD_SECRET')
  return invalid
}
