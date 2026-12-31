import type { components } from '@origin/api-client'
import { queryOptions } from '@tanstack/react-query'
import { api } from '../../shared/api'

type Schemas = components['schemas']
export type StorefrontDraft = Schemas['StorefrontResponse']
export type ShopAddress = Schemas['ShopAddressResponse']
export type Content = Schemas['StorefrontContent']
export type LibraryImage = Schemas['StorefrontImageResponse']
export type Product = Schemas['PublishedProduct']
export type Channel = Schemas['PublicBrandChannel']

/** The first part of every key here, so that all of it can be dropped together. */
export const storefrontKey = ['storefront'] as const

export const draftQuery = queryOptions({
  queryKey: [...storefrontKey, 'draft'],
  queryFn: ({ signal }) => api.get('/api/v1/brand/storefront/draft', { signal }),
  // The editor starts from what it is given first, so that must not be a copy from an earlier visit.
  gcTime: 0,
})

export const addressQuery = queryOptions({
  queryKey: [...storefrontKey, 'address'],
  queryFn: ({ signal }) => api.get('/api/v1/brand/shop-address', { signal }),
})

/** Whether guests can have a published version in front of them, or undefined if the address is not known. */
export function isSeen(
  { acknowledgedVersion, isRestricted }: StorefrontDraft,
  address: ShopAddress | undefined,
) {
  if (acknowledgedVersion === null || isRestricted) return false
  return address && !!address.slug
}

export const libraryQuery = queryOptions({
  queryKey: [...storefrontKey, 'images'],
  queryFn: ({ signal }) => api.get('/api/v1/brand/storefront/images', { signal }),
})

const pageSize = 100

/** Every product that can be shown now. All of them are needed to tell which ones in the draft no longer qualify. */
export const productsQuery = queryOptions({
  queryKey: [...storefrontKey, 'products'],
  queryFn: async ({ signal }) => {
    const products: Product[] = []
    for (;;) {
      const page = await api.get('/api/v1/brand/storefront/products', {
        query: { offset: products.length, limit: pageSize },
        signal,
      })
      products.push(...page)
      if (page.length < pageSize) return products
    }
  },
})

export const channelsQuery = queryOptions({
  queryKey: [...storefrontKey, 'channels'],
  queryFn: ({ signal }) => api.get('/api/v1/brand/storefront/channels', { signal }),
})
