import 'server-only'
import type { components } from '@origin/api-client'
import { cache } from 'react'
import { getApi } from '../../shared/api'
import { findPage } from '../../shared/public-page'

export type Shop = components['schemas']['PublicShopResponse']

/** One call for the page and its metadata, because the API counts each answer as a view. */
export const loadShop = cache(async (slug: string): Promise<Shop> => {
  const api = await getApi()
  return findPage(api.get('/api/v1/public/shops/{slug}', { path: { slug } }))
})

export const shopImageUrl = ({ brandId }: Shop, imageId: string) =>
  `/api/v1/public/brands/${brandId}/storefront/images/${imageId}`
