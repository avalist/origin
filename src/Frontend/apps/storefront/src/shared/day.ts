const day = new Intl.DateTimeFormat('th-TH', { dateStyle: 'medium', timeZone: 'Asia/Bangkok' })

/** The date in Thailand, such as 12 ธ.ค. 2569. */
export const formatDay = (time: string) => day.format(new Date(time))
