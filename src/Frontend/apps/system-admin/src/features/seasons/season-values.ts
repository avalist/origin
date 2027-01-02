import { ProblemDetailsError } from '@origin/api-client'
import { z } from 'zod'
import type { Season } from '../../shared/season'
import { today } from '../../shared/time'
import { fieldRules } from './labels'

/** What is in the form. An empty text is a field that is not filled in yet. */
export interface SeasonValues {
  name: string
  text: string
  firstDay: string
  lastDay: string
  lastRequestDay: string
  productLimit: string
}

/** The names that the API uses. */
export type SeasonField = keyof SeasonValues
const fields = ['name', 'text', 'firstDay', 'lastDay', 'lastRequestDay', 'productLimit'] as const

export const toValues = (season: Season | undefined): SeasonValues => ({
  name: season?.name ?? '',
  text: season?.text ?? '',
  firstDay: season?.firstDay ?? '',
  lastDay: season?.lastDay ?? '',
  lastRequestDay: season?.lastRequestDay ?? '',
  productLimit: season ? String(season.productLimit) : '',
})

/** Fixed days stay those of the season, whatever was typed before they were fixed. */
export const withFixedDays = (values: SeasonValues, season: Season | undefined): SeasonValues =>
  season?.areDaysFixed ? { ...values, firstDay: season.firstDay, lastDay: season.lastDay } : values

export const toContent = ({ name, text, productLimit, ...days }: SeasonValues) => ({
  ...days,
  name: name.trim(),
  text: text.trim(),
  productLimit: Number(productLimit),
})

/** Opening and closing change only the state, so what was typed can still be saved afterwards. */
export const hasSameContent = (one: Season, other: Season) =>
  fields.every((field) => one[field] === other[field])

export const hasOtherDays = (values: SeasonValues, season: Season) =>
  values.firstDay !== season.firstDay || values.lastDay !== season.lastDay

const dayLength = 86_400_000

/** Days are dates without a time, such as `2027-01-31`. Undefined while the day is not complete. */
export function addDays(day: string, count: number) {
  const time = Date.parse(`${day}T00:00:00Z`)
  return Number.isNaN(time)
    ? undefined
    : new Date(time + count * dayLength).toISOString().slice(0, 10)
}

/** How many days the season lasts, with the first and the last one. */
export const countDays = ({ firstDay, lastDay }: Pick<SeasonValues, 'firstDay' | 'lastDay'>) =>
  (Date.parse(lastDay) - Date.parse(firstDay)) / dayLength + 1

const isWithin = (length: number, shortest: number, longest: number) =>
  length >= shortest && length <= longest

/** These mirror the server's rules, which decide. `season` is what is saved now. */
export const schemaFor = (season: Season | undefined) =>
  z
    .object({
      name: z.string(),
      text: z.string(),
      firstDay: z.string(),
      lastDay: z.string(),
      lastRequestDay: z.string(),
      productLimit: z.string(),
    })
    .superRefine((typed, context) => {
      const values = withFixedDays(typed, season)
      const { firstDay, lastDay, lastRequestDay, productLimit } = values
      const refuse = (field: SeasonField, message = fieldRules[field]) =>
        context.addIssue({ code: 'custom', path: [field], message })
      const now = today()

      if (!isWithin(values.name.trim().length, 2, 40)) refuse('name')
      if (!isWithin(values.text.trim().length, 20, 200)) refuse('text')
      // A day that stays is not compared with today again, so that a running season can still be corrected.
      if (
        !firstDay ||
        (firstDay !== season?.firstDay && (firstDay <= now || firstDay > (addDays(now, 365) ?? '')))
      )
        refuse('firstDay')
      if (
        !lastDay ||
        (lastDay !== season?.lastDay && lastDay < now) ||
        (firstDay && !isWithin(countDays(values), 7, 31))
      )
        refuse('lastDay')
      if (
        !lastRequestDay ||
        (lastDay && lastRequestDay > lastDay) ||
        (lastRequestDay !== season?.lastRequestDay && lastRequestDay < now)
      )
        refuse('lastRequestDay')
      if (!/^\d+$/.test(productLimit) || !isWithin(Number(productLimit), 1, 10))
        refuse('productLimit')
      else if (season && Number(productLimit) < season.approvedCount)
        refuse('productLimit', `อนุมัติแล้ว ${season.approvedCount} สินค้า ใส่จำนวนน้อยกว่านี้ไม่ได้`)
    })

/** The fields that the server refused. */
export const refusedFields = (error: Error) =>
  error instanceof ProblemDetailsError ? fields.filter((field) => error.fieldErrors[field]) : []
