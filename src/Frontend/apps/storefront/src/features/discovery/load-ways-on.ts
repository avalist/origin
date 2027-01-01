import 'server-only'
import { getApi } from '../../shared/api'
import { findExtra } from '../../shared/public-page'
import type { FoundProducts } from './load-products'
import { choicesOf, type ProductQuery } from './product-query'

/** A search that asks for a little less. */
export interface WayOn {
  query: ProductQuery
  /** Some of the words, all words, one filter by its name, or all filters. Both prices are the filter `price`. */
  leavesOut: 'words' | 'q' | 'filters' | { filter: string }
  found: FoundProducts
}

/** Each word and each filter costs a request, so there is a limit for both. */
const mostOfEach = 4

/**
 * For a search that found nothing: what would find something, closest to the search first, and what there is at all.
 * What cannot be loaded is left out.
 */
export async function loadWaysOn(query: ProductQuery): Promise<{
  ways: WayOn[]
  all?: FoundProducts
}> {
  const api = await getApi()
  const find = async (less: ProductQuery) =>
    (
      await findExtra(api.get('/api/v1/public/products', { query: less }).then((found) => [found]))
    )[0]
  const tries = waysToTry(query)
  const [all, ...found] = await Promise.all([find({}), ...tries.map((way) => find(way.query))])
  return {
    all,
    ways: tries.flatMap((way, index) => {
      const products = found[index]
      return products && products.total > 0 ? [{ ...way, found: products }] : []
    }),
  }
}

function waysToTry(query: ProductQuery): Omit<WayOn, 'found'>[] {
  const asked = { ...query }
  delete asked.page
  const { q, sort, ...chosen } = asked
  const words = [...new Set(q?.split(/\s+/))]
  const filters = [...new Set(Object.keys(chosen).map(filterOf))]
  const ways: Omit<WayOn, 'found'>[] = []
  if (words.length > 1)
    for (const left of words.slice(-mostOfEach))
      ways.push({
        query: { ...asked, q: words.filter((word) => word !== left).join(' ') },
        leavesOut: 'words',
      })
  for (const filter of filters.slice(0, mostOfEach))
    ways.push({
      query: Object.fromEntries(
        Object.entries(asked).filter(([name]) => filterOf(name) !== filter),
      ),
      leavesOut: { filter },
    })
  if (filters.length > 1) ways.push({ query: { q, sort }, leavesOut: 'filters' })
  if (q) ways.push({ query: { ...chosen, sort }, leavesOut: 'q' })
  // Without any choice it is the whole list, which has a link of its own.
  return ways.filter((way) => choicesOf(way.query).some(([name]) => name !== 'sort'))
}

const filterOf = (name: string) => (['minPrice', 'maxPrice'].includes(name) ? 'price' : name)
