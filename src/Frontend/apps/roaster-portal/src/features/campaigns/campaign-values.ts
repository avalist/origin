import { formatDay } from '../../shared/labels'
import { fieldErrors } from './labels'
import type { Campaign, CampaignOptions, Season } from './queries'

/** What is in the form. An empty text is a field that is not filled in yet. */
export interface CampaignValues {
  type: string
  /** Only for a Seasonal Collection. Like the type, it cannot change after the first save. */
  seasonId: string
  /** The second one is only for a Brand Spotlight. */
  productIds: readonly [string, string]
  text: string
  imageId: string
  firstDay: string
  days: number | undefined
}

/** The names that the API uses. */
export type Field = 'type' | 'seasonId' | 'productIds' | 'text' | 'imageId' | 'firstDay' | 'days'
export type Problems = Partial<Record<Field, string>>

const shortestText = 20
export const longestText = 200

/** Whether the type also shows an image, a text and a second product. */
export const hasStory = (type: string) => type === 'brand_spotlight'

/** Whether the type joins a season, which also decides its days. */
export const isSeasonal = (type: string) => type === 'seasonal_collection'

export const toValues = (campaign: Campaign | undefined): CampaignValues => ({
  type: campaign?.type ?? '',
  seasonId: campaign?.season?.id ?? '',
  productIds: [campaign?.products[0]?.id ?? '', campaign?.products[1]?.id ?? ''],
  text: campaign?.text ?? '',
  imageId: campaign?.imageId ?? '',
  firstDay: campaign?.firstDay ?? '',
  days: campaign?.days ?? undefined,
})

/** What belongs to the type and can change. Something chosen for another type is left out. */
export function toContent({ type, productIds, text, imageId, firstDay, days }: CampaignValues) {
  const isStory = hasStory(type)
  const hasOwnDays = !isSeasonal(type)
  return {
    productIds: productIds.slice(0, isStory ? 2 : 1).filter((id) => id),
    text: (isStory && text.trim()) || null,
    imageId: (isStory && imageId) || null,
    firstDay: (hasOwnDays && firstDay) || null,
    days: (hasOwnDays && days) || null,
  }
}

/** What the first save sends. */
export const toCreation = (values: CampaignValues) => ({
  type: values.type,
  ...(isSeasonal(values.type) && { seasonId: values.seasonId }),
  ...toContent(values),
})

export const isSame = (one: CampaignValues, other: CampaignValues) =>
  JSON.stringify(toCreation(one)) === JSON.stringify(toCreation(other))

/** That of the request, or the chosen one before the first save. The options have only seasons that take requests. */
export const seasonOf = (
  { type, seasonId }: CampaignValues,
  campaign: Campaign | undefined,
  { seasons }: CampaignOptions,
): Season | undefined =>
  isSeasonal(type) ? (campaign?.season ?? seasons.find(({ id }) => id === seasonId)) : undefined

/** Whether its last day has passed. The earliest first day of a campaign is always tomorrow. */
export const isOver = ({ lastDay }: Season, options: CampaignOptions) =>
  addDays(lastDay, 1) < options.firstDay

export const periodsOf = (type: string, { types }: CampaignOptions) =>
  types.find((option) => option.type === type)?.periods ?? []

/** Keeps a period that the new type has too. Where there is only one, nobody has to choose it. */
export function withType(values: CampaignValues, type: string, options: CampaignOptions) {
  const periods = periodsOf(type, options)
  const days = periods.find((period) => period === values.days)
  return { ...values, type, days: days ?? (periods.length === 1 ? periods[0] : undefined) }
}

/** Days are dates without a time, such as `2027-01-31`. */
export function addDays(day: string, count: number) {
  const date = new Date(`${day}T00:00:00Z`)
  date.setUTCDate(date.getUTCDate() + count)
  return date.toISOString().slice(0, 10)
}

export const lastDayOf = ({ firstDay, days }: CampaignValues) =>
  firstDay && days ? addDays(firstDay, days - 1) : undefined

/** The latest day to start, so that the campaign still ends in time. */
export const latestStart = ({ type, days }: CampaignValues, options: CampaignOptions) =>
  addDays(options.lastDay, 1 - (days ?? periodsOf(type, options)[0] ?? 1))

/** What keeps the form from being saved or, with `isSending`, from being sent. The server checks everything again. */
export function findProblems(
  values: CampaignValues,
  /** Absent before the first save. */
  campaign: Campaign | undefined,
  options: CampaignOptions,
  isSending: boolean,
): Problems {
  if (!values.type) return { type: 'เลือกประเภท' }
  const problems: Problems = {}
  if (
    isSeasonal(values.type) &&
    !campaign &&
    !options.seasons.some(({ id, campaignId }) => id === values.seasonId && !campaignId)
  )
    problems.seasonId = fieldErrors.campaign_season_invalid
  const { productIds, text, imageId, firstDay, days } = toContent(values)
  const latest = latestStart(values, options)
  if (firstDay && (firstDay < options.firstDay || firstDay > latest))
    problems.firstDay = `เลือกวันเริ่มตั้งแต่ ${formatDay(options.firstDay)} ถึง ${formatDay(latest)}`
  if (text && text.length > longestText) problems.text = fieldErrors.campaign_text_invalid
  if (!isSending) return problems

  if (productIds.length === 0) problems.productIds = 'เลือกสินค้า'
  if (hasStory(values.type)) {
    if (!imageId) problems.imageId = 'เลือกภาพ'
    if (!text || text.length < shortestText) problems.text = fieldErrors.campaign_text_invalid
  }
  if (isSeasonal(values.type)) return problems
  if (!days) problems.days = 'เลือกระยะเวลา'
  if (!firstDay) problems.firstDay = 'เลือกวันเริ่ม'
  return problems
}

/**
 * The highest number of campaigns of other brands in the same place on any one of the days. Undefined while the place
 * or the days are not known.
 */
export function countSharing(values: CampaignValues, { shared, products }: CampaignOptions) {
  const { type, firstDay, productIds } = values
  const lastDay = lastDayOf(values)
  const taste =
    type === 'featured_product' ? products.find(({ id }) => id === productIds[0])?.taste : null
  if (!lastDay || taste === undefined) return undefined
  // Launches share their place only with those that start on the same day.
  const until = type === 'product_launch' ? firstDay : lastDay
  return shared
    .filter((row) => row.type === type && (row.taste ?? null) === taste)
    .filter(({ day }) => day >= firstDay && day <= until)
    .reduce((highest, { count }) => Math.max(highest, count), 0)
}
