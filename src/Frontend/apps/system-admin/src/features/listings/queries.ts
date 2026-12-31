import { ProblemDetailsError, type components } from '@origin/api-client'
import { queryOptions, useInfiniteQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '../../shared/api'

type Schemas = components['schemas']
export type Listing = Schemas['ListingResponse']
export type Revision = Schemas['ReviewedRevisionResponse']
export type Reviewed = Schemas['ReviewedContentResponse']
export type Content = Reviewed['content']

/** One product of one brand. */
export interface ListingId {
  brandId: string
  productId: string
}

export const listingFilters = ['review', 'published'] as const
export type ListingFilter = (typeof listingFilters)[number]

const listingsKey = ['listings'] as const

export const useListings = (filter: ListingFilter) =>
  useInfiniteQuery({
    queryKey: [...listingsKey, filter],
    queryFn: ({ signal, pageParam }) =>
      api.get('/api/v1/admin/listings', {
        // What is in review is what the server lists without a filter.
        query: { Filter: filter === 'review' ? undefined : filter, Cursor: pageParam },
        signal,
      }),
    initialPageParam: undefined as string | undefined,
    getNextPageParam: (page) => page.nextCursor ?? undefined,
    refetchInterval: 60_000,
  })

/** Every version with its status. The content of each is asked for one version at a time. */
export const listingQuery = ({ brandId, productId }: ListingId) =>
  queryOptions({
    queryKey: ['listing', brandId, productId],
    queryFn: ({ signal }) =>
      api.get('/api/v1/admin/brands/{brandId}/listings/{productId}', {
        path: { brandId, productId },
        signal,
      }),
  })

/** The brand of a product. Its products are hidden while nobody from it has signed in for a long time. */
export const listingBrandQuery = (brandId: string) =>
  queryOptions({
    queryKey: ['listing-brand', brandId],
    queryFn: ({ signal }) =>
      api.get('/api/v1/admin/brands/{id}', { path: { id: brandId }, signal }),
  })

/**
 * What was published never changes, but the live price and availability do. The status in this answer can be older than
 * the listing, so read it from there.
 */
export const contentQuery = ({ brandId, productId }: ListingId, revisionId: string) =>
  queryOptions({
    queryKey: ['listing-content', brandId, productId, revisionId],
    queryFn: ({ signal }) =>
      api.get('/api/v1/admin/brands/{brandId}/listings/{productId}/revisions/{revisionId}', {
        path: { brandId, productId, revisionId },
        signal,
      }),
  })

/** An image never changes. It is private, so it is forgotten once it is no longer on the screen. */
export const imageQuery = (
  { brandId, productId }: ListingId,
  revisionId: string,
  imageId: string,
) =>
  queryOptions({
    queryKey: ['listing-image', brandId, productId, revisionId, imageId],
    queryFn: async ({ signal }) => {
      const { content } = await api.download(
        '/api/v1/admin/brands/{brandId}/listings/{productId}/revisions/{revisionId}/images/{imageId}',
        { path: { brandId, productId, revisionId, imageId }, signal },
      )
      return content
    },
    staleTime: Infinity,
    gcTime: 0,
  })

/** True when the server no longer shows this to the operator, so what was read before must leave the screen. */
export const isLost = (error: Error | null) =>
  error instanceof ProblemDetailsError && (error.status === 403 || error.status === 404)

/** Records a decision about a version, or puts it into review. `onSaved` runs once the page shows the result. */
export function useListingDecision<Values>(
  id: ListingId,
  send: (values: Values) => Promise<unknown>,
  onSaved: (values: Values) => void,
) {
  const client = useQueryClient()
  const refresh = () =>
    Promise.all([
      client.invalidateQueries({ queryKey: listingQuery(id).queryKey }),
      client.invalidateQueries({ queryKey: listingsKey }),
    ])
  return useMutation({
    mutationFn: send,
    onSuccess: async (_, values) => {
      await refresh()
      onSaved(values)
    },
    // Someone else may have been first, or this was saved although no answer arrived.
    onError: refresh,
  })
}
