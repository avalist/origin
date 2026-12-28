import { z } from 'zod'

export const filterNames = ['action', 'outcome', 'actor', 'type', 'target', 'from', 'to'] as const
export type Filters = Record<(typeof filterNames)[number], string>

export const readFilters = (params: URLSearchParams) =>
  Object.fromEntries(filterNames.map((name) => [name, params.get(name) ?? ''])) as Filters

/** Only the filters that are set, for the address. */
export const writeFilters = (filters: Partial<Filters>) =>
  new URLSearchParams(
    filterNames.flatMap((name) => {
      const value = filters[name]?.trim()
      return value ? [[name, value]] : []
    }),
  )

export const filterSchema = z
  .object(
    Object.fromEntries(filterNames.map((name) => [name, z.string()])) as Record<
      keyof Filters,
      z.ZodString
    >,
  )
  .refine(({ from, to }) => !from || !to || from <= to, {
    path: ['to'],
    message: 'ต้องเป็นวันเดียวกับวันเริ่มหรือหลังจากนั้น',
  })

/** The start of a calendar day in Thailand. An address can hold anything, and what is not a date is ignored. */
function startOf(day: string, daysLater = 0) {
  const time = Date.parse(`${day}T00:00:00+07:00`) + daysLater * 86_400_000
  return Number.isNaN(time) ? undefined : new Date(time).toISOString()
}

export const toQuery = (filters: Filters) => ({
  Action: filters.action || undefined,
  Outcome: filters.outcome || undefined,
  ActorId: filters.actor || undefined,
  TargetType: filters.type || undefined,
  TargetId: filters.target || undefined,
  From: startOf(filters.from),
  // The server leaves out the end itself, and the operator means the whole of the last day.
  To: startOf(filters.to, 1),
})
