export const timeZone = 'Asia/Bangkok'
const time = new Intl.DateTimeFormat('th-TH', { dateStyle: 'long', timeStyle: 'short', timeZone })

const day = new Intl.DateTimeFormat('th-TH', { dateStyle: 'medium', timeZone })

export const formatTime = (value: string) => time.format(new Date(value))

/** The date of a moment, short enough for a table. */
export const formatDay = (value: string) => day.format(new Date(value))
