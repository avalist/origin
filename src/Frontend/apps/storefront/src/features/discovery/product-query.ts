import type { paths } from '@origin/api-client'

export type ProductQuery = NonNullable<
  paths['/api/v1/public/products']['get']['parameters']['query']
>
export type SearchParams = Record<string, string | string[] | undefined>

const single = ['q', 'category', 'minPrice', 'maxPrice', 'sort'] as const
const several = [
  'taste',
  'tag',
  'brand',
  'origin',
  'process',
  'roast',
  'type',
  'processing',
  'intendedUse',
  'cacaoOrigin',
  'format',
] as const

/**
 * What the address asks for, in the names of the API. A form without JavaScript also sends the fields that were left
 * empty, and they do not count. The API decides whether the rest can be used.
 */
export function readProductQuery(params: SearchParams): ProductQuery {
  const query: ProductQuery = {}
  for (const name of single) {
    const value = valuesOf(params[name])[0]?.trim()
    if (value) query[name] = value
  }
  for (const name of several) {
    const values = valuesOf(params[name])
    if (values.length > 0) query[name] = values
  }
  if (valuesOf(params.available).includes('true')) query.available = true
  const page = readPage(params)
  if (page !== 1) query.page = page
  return query
}

/** Page 0 does not exist, so the API refuses it like every other page that it does not have. */
export function readPage({ page }: SearchParams): number {
  const text = valuesOf(page)[0]
  if (!text) return 1
  return /^\d{1,3}$/.test(text) ? Number(text) : 0
}

/** Without the page, each name with each of its values, as in a form. */
export const choicesOf = (query: ProductQuery): [name: string, value: string][] =>
  Object.entries(query)
    .filter(([name, value]) => name !== 'page' && value !== undefined)
    .flatMap(([name, value]) =>
      (Array.isArray(value) ? value : [value]).map((item): [string, string] => [
        name,
        String(item),
      ]),
    )

export function productsAddress(query: ProductQuery, page = 1): string {
  const params = new URLSearchParams(choicesOf(query))
  if (page > 1) params.append('page', String(page))
  return params.size ? `/products?${params}` : '/products'
}

const valuesOf = (value: string | string[] | undefined): string[] =>
  [value ?? []].flat().filter((item) => item !== '')
