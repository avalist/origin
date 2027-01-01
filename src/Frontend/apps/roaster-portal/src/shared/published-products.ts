import type { components } from '@origin/api-client'
import { api } from './api'

export type PublishedProduct = components['schemas']['PublishedProduct']

const pageSize = 100

/** Every published product of the brand. */
export async function listPublishedProducts(signal: AbortSignal) {
  const products: PublishedProduct[] = []
  for (;;) {
    const page = await api.get('/api/v1/brand/storefront/products', {
      query: { offset: products.length, limit: pageSize },
      signal,
    })
    products.push(...page)
    if (page.length < pageSize) return products
  }
}
