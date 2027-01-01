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

/** Everything of the last week and a little more, for the home page, which must also work without it. */
export async function loadNewest(now: Date): Promise<NewReleases['items']> {
  const weekAgo = now.getTime() - 7 * 86_400_000
  const found: NewReleases['items'] = []
  // A very busy week loses its oldest days.
  for (let page = 1; page <= 5; page++) {
    const items = await findExtra(loadNewReleases(page).then((releases) => releases.items))
    found.push(...items)
    const oldest = items.at(-1)?.firstPublishedAt
    if (!oldest || Date.parse(oldest) < weekAgo) break
  }
  return found
}

/** What the home page knows about one taste. */
export interface TasteScene {
  taste: string
  products: FoundProducts['items']
  /** Null if it could not be loaded. */
  total: number | null
}

export interface HomeShop {
  slug: string
  name: string
  /** What it sells now. The codes of the categories, the one with the most products first. */
  categories: string[]
  /** Null if the page of the shop cannot be opened, because only that page tells it. */
  province: string | null
  /** What the shop says first on its own page. */
  opening: string | null
  /** A few products that have a picture, of different tastes if possible. */
  products: FoundProducts['items']
  /** Whether the page of the shop can be opened. A brand can have products without one. */
  hasPage: boolean
}

const shopPictures = 3

export type BrandOption = FoundProducts['filters'][number]['options'][number]

/** The first page of the products of one taste. */
export interface FoundTaste {
  taste: string
  items: FoundProducts['items']
  /** Null if it could not be loaded. */
  total: number | null
}

const findForHome = async (query: ProductQuery) => {
  const api = await getApi()
  return (
    await findExtra(api.get('/api/v1/public/products', { query }).then((found) => [found]))
  )[0]
}

/** What the home page chooses from: products of each taste, and all brands. What cannot be loaded is empty. */
export async function loadTastes(): Promise<{ tastes: FoundTaste[]; brands: BrandOption[] }> {
  const [all, ...tastes] = await Promise.all([
    findForHome({}),
    ...tasteCodes.map((taste) => findForHome({ taste: [taste] })),
  ])
  return {
    tastes: tasteCodes.map((taste, index) => ({
      taste,
      items: tastes[index]?.items ?? [],
      total: tastes[index]?.total ?? null,
    })),
    brands: optionsOf('brand', all),
  }
}

/** Each brand costs two requests, so a page has only a few. */
const brandsOnPage = 12

export interface BrandList {
  /** Every category that has products, whichever is chosen. */
  categories: BrandOption[]
  shops: HomeShop[]
  total: number
  page: number
  pageCount: number
}

/** The brands that have products now, by name. Without the list itself there is nothing to show, so that is thrown. */
export async function loadBrands(page: number, category?: string): Promise<BrandList> {
  const api = await getApi()
  const found = await api.get('/api/v1/public/products', { query: { category } })
  // An unknown category comes back as a chosen option without products.
  const categories = optionsOf('category', found).filter(({ count }) => count > 0)
  const brands = optionsOf('brand', found)
  const first = (page - 1) * brandsOnPage
  return {
    categories,
    shops: await loadShops(brands.slice(first, first + brandsOnPage), category),
    total: brands.length,
    page,
    pageCount: Math.ceil(brands.length / brandsOnPage),
  }
}

/**
 * Adds to each brand what helps to choose one. What cannot be loaded is empty.
 *
 * @param category Only products of this category are pictured.
 */
export async function loadShops(
  brands: readonly BrandOption[],
  category?: string,
): Promise<HomeShop[]> {
  const ahead = await getApi({ isAhead: true })
  const findShop = async (slug: string) =>
    (
      await findExtra(
        ahead.get('/api/v1/public/shops/{slug}', { path: { slug } }).then((shop) => [shop]),
      )
    )[0]
  return Promise.all(
    brands.map(async ({ value, label }) => {
      const [shop, found] = await Promise.all([
        findShop(value),
        findForHome({ brand: [value], category }),
      ])
      return {
        slug: value,
        name: label,
        categories: [...optionsOf('category', found)]
          .sort((a, b) => b.count - a.count)
          .map((category) => category.value),
        province: shop?.seller.province ?? null,
        opening: shop?.blocks.find(({ type }) => type === 'hero')?.heading ?? null,
        products: pickPictures(found?.items ?? []),
        hasPage: shop !== undefined,
      }
    }),
  )
}

const tasteCodes = ['fresh', 'sweet', 'smooth', 'intense']

const optionsOf = (name: string, found?: FoundProducts) =>
  found?.filters.find(({ field }) => field === name)?.options ?? []

function pickPictures(items: FoundProducts['items']): FoundProducts['items'] {
  const pictured = items.filter(({ coverImageId }) => coverImageId !== null)
  const isFirstOfTaste = ({ primaryTaste }: (typeof pictured)[number], index: number) =>
    pictured.findIndex((item) => item.primaryTaste === primaryTaste) === index
  return [
    ...pictured.filter(isFirstOfTaste),
    ...pictured.filter((item, index) => !isFirstOfTaste(item, index)),
  ].slice(0, shopPictures)
}
