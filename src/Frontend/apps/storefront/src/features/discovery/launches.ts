import type { Campaigns } from './load-campaigns'
import type { NewReleases } from './load-products'

type Release = NewReleases['items'][number]

/** What the stage needs to know of a product, whether its brand pays or not. */
export type StageProduct = Pick<
  Release,
  'id' | 'brandId' | 'slug' | 'brandName' | 'title' | 'category' | 'primaryTaste' | 'coverImageId'
>

/** One day of the week that ends today. */
export interface Launch {
  daysAgo: number
  day: Date
  product?: StageProduct
  /** Whether the brand pays for this place. Then it must have the label. */
  isSponsored: boolean
}

const dayMs = 86_400_000
/** Counts calendar days in Thailand, which is always seven hours ahead. */
const dayNumber = (time: Date) => Math.floor((time.getTime() + 7 * 3_600_000) / dayMs)

/**
 * One product for each of the last seven days, oldest day first. A sponsored launch takes its first day, and its
 * product does not also stand on another day as a normal one. Without a launch, a day with several products takes the
 * category that the week has shown least, then a brand that is not there yet, then the newest. A stage needs an image,
 * so a product without one is left out.
 *
 * @param releases Newest first.
 * @param launches At most one for each day.
 */
export function pickLaunches(
  releases: readonly Release[],
  launches: Campaigns['launches'],
  now: Date,
): Launch[] {
  const today = dayNumber(now)
  const chosen: StageProduct[] = launches.map(({ product }) => product)
  const sponsored = new Set(chosen.map(({ id }) => id))
  const shown = (release: Release) =>
    chosen.filter(({ category }) => category === release.category).length * 10 +
    chosen.filter(({ brandId }) => brandId === release.brandId).length
  return Array.from({ length: 7 }, (_, daysAgo) => {
    const day = new Date(now.getTime() - daysAgo * dayMs)
    // A date without a time is midnight in UTC, so this counts the same days.
    const launch = launches.find(({ firstDay }) => today - Date.parse(firstDay) / dayMs === daysAgo)
    if (launch) return { daysAgo, day, product: launch.product, isSponsored: true }
    const [product] = releases
      .filter(
        ({ id, coverImageId, firstPublishedAt }) =>
          !sponsored.has(id) &&
          coverImageId !== null &&
          firstPublishedAt !== null &&
          today - dayNumber(new Date(firstPublishedAt)) === daysAgo,
      )
      .sort((a, b) => shown(a) - shown(b))
    if (product) chosen.push(product)
    return { daysAgo, day, product, isSponsored: false }
  }).reverse()
}
