export const timeZone = 'Asia/Bangkok'
const time = new Intl.DateTimeFormat('th-TH', { dateStyle: 'long', timeStyle: 'short', timeZone })

const day = new Intl.DateTimeFormat('th-TH', { dateStyle: 'medium', timeZone })

export const formatTime = (value: string) => time.format(new Date(value))

/** The date of a moment, short enough for a table. */
export const formatDay = (value: string) => day.format(new Date(value))

const date = new Intl.DateTimeFormat('th-TH', { dateStyle: 'long', timeZone })

/** Takes a calendar date, such as 2026-12-28. */
export function formatDate(value: string) {
  const day = new Date(`${value}T00:00:00+07:00`)
  // A year that is still being typed can be out of range.
  return Number.isNaN(day.getTime()) ? value : date.format(day)
}

/** Today in Thailand, which decides what the server accepts, as 2026-12-28. */
export function today() {
  const parts = new Intl.DateTimeFormat('en-US-u-ca-gregory-nu-latn', {
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    timeZone,
  }).formatToParts(new Date())
  const part = (type: string) => parts.find((item) => item.type === type)?.value
  return `${part('year')}-${part('month')}-${part('day')}`
}
