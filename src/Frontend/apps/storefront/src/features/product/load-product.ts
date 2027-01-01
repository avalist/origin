import 'server-only'
import type { components } from '@origin/api-client'
import { notFound } from 'next/navigation'
import { cache } from 'react'
import { getApi } from '../../shared/api'
import { findExtra, findPage } from '../../shared/public-page'

export type ProductAnswer = components['schemas']['PublicProductResponse']
export type RelatedProducts = components['schemas']['RelatedProductsResponse']['items']

const productIdFormat = /^[\da-f]{8}(-[\da-f]{4}){3}-[\da-f]{12}$/i

/** One call for the page and its metadata, because the API counts each answer as a view. */
export const loadProduct = cache(
  async (slug: string, productId: string): Promise<ProductAnswer> => {
    // The API has no route for such an address, so its answer would not be `page_unknown`.
    if (!productIdFormat.test(productId)) notFound()
    const api = await getApi()
    return findPage(
      api.get('/api/v1/public/shops/{slug}/products/{productId}', { path: { slug, productId } }),
    )
  },
)

/** Similar products of all brands. The page must also work without them, so it waits only briefly. */
export async function loadRelated(slug: string, productId: string): Promise<RelatedProducts> {
  if (!productIdFormat.test(productId)) return []
  const api = await getApi()
  return findExtra(
    api
      .get('/api/v1/public/shops/{slug}/products/{productId}/related', {
        path: { slug, productId },
        timeoutMs: 1_000,
      })
      .then(({ items }) => items),
  )
}

export const productImageUrl = ({ brandId, product }: ProductAnswer, imageId: string) =>
  `/api/v1/public/brands/${brandId}/products/${product.id}/images/${imageId}`
