import type { components } from '@origin/api-client'
import { infiniteQueryOptions, queryOptions } from '@tanstack/react-query'
import { api } from '../../shared/api'
import { listPublishedProducts } from '../../shared/published-products'

export type Update = components['schemas']['UpdateResponse']

/** The first part of every key here, so that all of it can be dropped together. */
export const updatesKey = ['updates'] as const

export const updatesQuery = infiniteQueryOptions({
  queryKey: [...updatesKey, 'list'],
  queryFn: ({ signal, pageParam }) =>
    api.get('/api/v1/brand/updates', { query: { before: pageParam }, signal }),
  initialPageParam: undefined as string | undefined,
  getNextPageParam: (page) => page.next ?? undefined,
})

export const addressQuery = queryOptions({
  queryKey: [...updatesKey, 'address'],
  queryFn: ({ signal }) => api.get('/api/v1/brand/shop-address', { signal }),
})

/** What an update can name. The server refuses this to a brand without a valid approval. */
export const productsQuery = queryOptions({
  queryKey: [...updatesKey, 'products'],
  queryFn: ({ signal }) => listPublishedProducts(signal),
})
