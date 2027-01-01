import type { components } from '@origin/api-client'
import { infiniteQueryOptions, queryOptions } from '@tanstack/react-query'
import { useLostAccess } from '../../shared/access'
import { api } from '../../shared/api'

type Schemas = components['schemas']
export type Draft = Schemas['DraftResponse']
export type Replacement = Schemas['ProductReplacement']
export type CampaignUse = Schemas['CampaignUseResponse']
export type ProductSummary = Schemas['ProductSummary']
export type ProductOptions = Schemas['ProductOptions']
export type Term = Schemas['TaxonomyTermResponse']
export type Revision = Schemas['ListingRevisionResponse']
export type RevisionContent = Schemas['ListingContentResponse']

/** The first part of every key here, so that all of it can be dropped together. */
const productsKey = ['products'] as const
const pageSize = 20

export const productsQuery = infiniteQueryOptions({
  queryKey: [...productsKey, 'list'],
  queryFn: ({ signal, pageParam }) =>
    api.get('/api/v1/brand/products', { query: { offset: pageParam, limit: pageSize }, signal }),
  initialPageParam: 0,
  getNextPageParam: (page, _, offset) => (page.length < pageSize ? undefined : offset + pageSize),
})

export const optionsQuery = queryOptions({
  queryKey: [...productsKey, 'options'],
  queryFn: ({ signal }) => api.get('/api/v1/brand/products/options', { signal }),
})

export const draftQuery = (id: string) =>
  queryOptions({
    queryKey: [...productsKey, 'draft', id],
    queryFn: ({ signal }) => api.get('/api/v1/brand/products/{id}', { path: { id }, signal }),
  })

/** Every version of a product, newest first. */
export const revisionsQuery = (id: string) =>
  queryOptions({
    queryKey: [...productsKey, 'revisions', id],
    queryFn: ({ signal }) =>
      api.get('/api/v1/brand/products/{id}/revisions', { path: { id }, signal }),
  })

export const revisionQuery = (id: string, revisionId: string) =>
  queryOptions({
    queryKey: [...productsKey, 'revision', id, revisionId],
    queryFn: ({ signal }) =>
      api.get('/api/v1/brand/products/{id}/revisions/{revisionId}', {
        path: { id, revisionId },
        signal,
      }),
  })

/**
 * An image never changes. It is private, so it is forgotten once it is no longer on the screen. A version
 * keeps its images after they leave the draft, and only gives them out with its own ID.
 */
export const imageQuery = (id: string, imageId: string, revisionId?: string) =>
  queryOptions({
    queryKey: [...productsKey, 'image', id, imageId, revisionId ?? 'draft'],
    queryFn: async ({ signal }) => {
      const { content } = revisionId
        ? await api.download(
            '/api/v1/brand/products/{id}/revisions/{revisionId}/images/{imageId}',
            { path: { id, revisionId, imageId }, signal },
          )
        : await api.download('/api/v1/brand/products/{id}/images/{imageId}', {
            path: { id, imageId },
            signal,
          })
      return content
    },
    staleTime: Infinity,
    gcTime: 0,
  })

/** See `useLostAccess` in `shared`. */
export const useLostProducts = (error: Error | null) => useLostAccess(error, productsKey)
