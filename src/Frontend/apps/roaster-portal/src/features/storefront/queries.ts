import type { components } from '@origin/api-client'
import { queryOptions } from '@tanstack/react-query'
import { api } from '../../shared/api'

type Schemas = components['schemas']
export type Preview = Schemas['EarlierPreviewResponse']
export type StorefrontDraft = Schemas['EarlierStorefrontResponse']
export type Content = Schemas['EarlierContent']
export type LibraryImage = Schemas['StorefrontImageResponse']
export type Product = Schemas['ApprovedProduct']

/** The first part of every key here, so that all of it can be dropped together. */
export const storefrontKey = ['storefront'] as const

export const previewQuery = queryOptions({
  queryKey: [...storefrontKey, 'preview'],
  queryFn: ({ signal }) => api.get('/api/v1/brand/storefront/preview', { signal }),
  // The draft and what qualifies can change while this page is closed.
  gcTime: 0,
})

export const draftQuery = queryOptions({
  queryKey: [...storefrontKey, 'draft'],
  queryFn: ({ signal }) => api.get('/api/v1/brand/storefront', { signal }),
  // The editor starts from what it is given first, so that must not be a copy from an earlier visit.
  gcTime: 0,
})

export const libraryQuery = queryOptions({
  queryKey: [...storefrontKey, 'images'],
  queryFn: ({ signal }) => api.get('/api/v1/brand/storefront/images', { signal }),
})

const pageSize = 100

/** Every product that can be added now. All of them are needed to tell which ones in the draft no longer qualify. */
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
