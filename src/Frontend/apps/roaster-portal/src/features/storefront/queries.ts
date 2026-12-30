import type { components } from '@origin/api-client'
import { queryOptions } from '@tanstack/react-query'
import { api } from '../../shared/api'

export type Preview = components['schemas']['StorefrontPreviewResponse']

/** The first part of every key here, so that all of it can be dropped together. */
export const storefrontKey = ['storefront'] as const

export const previewQuery = queryOptions({
  queryKey: [...storefrontKey, 'preview'],
  queryFn: ({ signal }) => api.get('/api/v1/brand/storefront/preview', { signal }),
  // The draft and what qualifies can change while this page is closed.
  gcTime: 0,
})
