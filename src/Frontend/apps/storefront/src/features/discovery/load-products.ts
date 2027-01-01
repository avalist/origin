import 'server-only'
import { ProblemDetailsError, type components } from '@origin/api-client'
import { getApi } from '../../shared/api'
import { findExtra } from '../../shared/public-page'
import type { ProductQuery } from './product-query'

export type FoundProducts = components['schemas']['DiscoveredProductsResponse']
export type NewReleases = components['schemas']['NewReleasesResponse']

/** Gives the names of the fields that cannot be used, if that is why there is no answer. Other failures are thrown. */
export async function findProducts(
  query: ProductQuery,
): Promise<{ found: FoundProducts } | { unusable: string[] }> {
  const api = await getApi()
  try {
    return { found: await api.get('/api/v1/public/products', { query }) }
  } catch (error) {
    const unusable =
      error instanceof ProblemDetailsError
        ? Object.entries(error.fieldErrors)
            .filter(([, errors]) => errors.some(({ code }) => code === 'search_invalid'))
            .map(([field]) => field)
        : []
    if (unusable.length === 0) throw error
    return { unusable }
  }
}

export async function loadNewReleases(page: number): Promise<NewReleases> {
  const api = await getApi()
  return api.get('/api/v1/public/new-releases', { query: { page } })
}

/** The first few for the home page, which must also work without them. */
export async function loadNewest(count: number): Promise<NewReleases['items']> {
  return (await findExtra(loadNewReleases(1).then(({ items }) => items))).slice(0, count)
}

/** What the home page knows about one taste. */
export interface TasteScene {
  taste: string
  products: FoundProducts['items']
  /** Null if it could not be loaded. */
  total: number | null
  /** The addresses of the shops that have it. */
  shops: string[]
}

/** The first products of each taste, and everything in general. What cannot be loaded is empty. */
export async function loadHome(): Promise<{
  scenes: TasteScene[]
  shops: { slug: string; name: string; count: number }[]
  products: FoundProducts['items']
}> {
  const api = await getApi()
  const find = async (query: ProductQuery) =>
    (await findExtra(api.get('/api/v1/public/products', { query }).then((found) => [found])))[0]
  const [all, ...tastes] = await Promise.all([
    find({}),
    ...tasteCodes.map((taste) => find({ taste: [taste] })),
  ])
  return {
    scenes: tasteCodes.map((taste, index) => ({
      taste,
      products: tastes[index]?.items.slice(0, 3) ?? [],
      total: tastes[index]?.total ?? null,
      shops: brandsOf(tastes[index]).map(({ value }) => value),
    })),
    shops: brandsOf(all).map(({ value, label, count }) => ({ slug: value, name: label, count })),
    products: all?.items ?? [],
  }
}

const tasteCodes = ['fresh', 'sweet', 'smooth', 'intense']

const brandsOf = (found?: FoundProducts) =>
  found?.filters.find(({ field }) => field === 'brand')?.options ?? []
