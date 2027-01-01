import type { Launch } from './launches'
import type { Campaigns } from './load-campaigns'
import type { BrandOption, FoundTaste, TasteScene } from './load-products'

const sceneSize = 3
/** The home page names only a few shops. */
const homeShops = 5

/**
 * Keeps the home page from showing the same thing again. It looks at what the stage and the campaigns already show,
 * and lets others go first. Something that was shown still fills a place that would be empty. What brands pay for is
 * never changed here.
 */
export function pickVaried(
  { tastes, brands }: { tastes: readonly FoundTaste[]; brands: readonly BrandOption[] },
  days: readonly Launch[],
  campaigns: Campaigns,
): { scenes: TasteScene[]; shops: BrandOption[] } {
  const launched = days.flatMap(({ product }) => product ?? [])
  const shownProducts = new Set([
    ...launched.map(({ id }) => id),
    ...Object.values(campaigns).flatMap((products) => products.map(({ id }) => id)),
  ])
  const timesNamed = new Map<string, number>()
  const name = (slug: string) => timesNamed.set(slug, (timesNamed.get(slug) ?? 0) + 1)
  launched.forEach(({ slug }) => name(slug))
  Object.values(campaigns).forEach((products) => products.forEach(({ brand }) => name(brand.slug)))
  // It has a large place of its own, so it goes last elsewhere.
  const [spotlight] = campaigns.spotlight
  if (spotlight) timesNamed.set(spotlight.brand.slug, 100)

  const scenes = tastes.map(({ taste, items, total }) => {
    // No picture, already shown, then its brand and its category.
    const products = pickCheapest(items, sceneSize, (item, chosen) => {
      const sameBrand = chosen.filter(({ slug }) => slug === item.slug).length
      const sameCategory = chosen.filter(({ category }) => category === item.category).length
      return (
        (item.coverImageId === null ? 10_000 : 0) +
        (shownProducts.has(item.id) ? 1_000 : 0) +
        sameBrand * 200 +
        sameCategory * 20 +
        (timesNamed.get(item.slug) ?? 0)
      )
    })
    products.forEach(({ slug }) => name(slug))
    return { taste, products, total }
  })

  // The first product that is known of a brand tells what it makes.
  const categoryOf = ({ value }: BrandOption) =>
    tastes.flatMap(({ items }) => items).find(({ slug }) => slug === value)?.category
  const chosen = pickCheapest(
    brands,
    homeShops,
    (brand, others) =>
      (timesNamed.get(brand.value) ?? 0) +
      others.filter((other) => categoryOf(other) === categoryOf(brand)).length * 2,
  )
  // In the order of the list, so that the places say nothing about a brand.
  return { scenes, shops: brands.filter((brand) => chosen.includes(brand)) }
}

/** Takes one at a time, because the cost depends on those already chosen. The first of equals wins. */
function pickCheapest<T>(
  items: readonly T[],
  count: number,
  costOf: (item: T, chosen: readonly T[]) => number,
): T[] {
  const chosen: T[] = []
  const left = [...items]
  while (chosen.length < count && left.length > 0) {
    const costs = left.map((item) => costOf(item, chosen))
    chosen.push(...left.splice(costs.indexOf(Math.min(...costs)), 1))
  }
  return chosen
}
