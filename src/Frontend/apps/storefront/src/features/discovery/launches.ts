import type { NewReleases } from './load-products'

type Release = NewReleases['items'][number]

/** One day of the week that ends today. */
export interface Launch {
  daysAgo: number
  day: Date
  product?: Release
}

const dayMs = 86_400_000
/** Counts calendar days in Thailand, which is always seven hours ahead. */
const dayNumber = (time: Date) => Math.floor((time.getTime() + 7 * 3_600_000) / dayMs)

/**
 * One product for each of the last seven days, oldest day first. A day with several takes the category that the week
 * has shown least, then a brand that is not there yet, then the newest. A stage needs an image, so a product without
 * one is left out.
 *
 * @param releases Newest first.
 */
export function pickLaunches(releases: readonly Release[], now: Date): Launch[] {
  const chosen: Release[] = []
  const shown = (release: Release) =>
    chosen.filter(({ category }) => category === release.category).length * 10 +
    chosen.filter(({ brandId }) => brandId === release.brandId).length
  return Array.from({ length: 7 }, (_, daysAgo) => {
    const [product] = releases
      .filter(
        ({ coverImageId, firstPublishedAt }) =>
          coverImageId !== null &&
          firstPublishedAt !== null &&
          dayNumber(now) - dayNumber(new Date(firstPublishedAt)) === daysAgo,
      )
      .sort((a, b) => shown(a) - shown(b))
    if (product) chosen.push(product)
    return { daysAgo, day: new Date(now.getTime() - daysAgo * dayMs), product }
  }).reverse()
}
