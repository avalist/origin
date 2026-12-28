export const timeZone = 'Asia/Bangkok'
const time = new Intl.DateTimeFormat('th-TH', { dateStyle: 'long', timeStyle: 'short', timeZone })

export const formatTime = (value: string) => time.format(new Date(value))
