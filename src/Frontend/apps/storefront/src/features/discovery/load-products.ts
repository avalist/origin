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
