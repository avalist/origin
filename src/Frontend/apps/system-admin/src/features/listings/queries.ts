import { ProblemDetailsError, type components } from '@origin/api-client'
import { queryOptions, useInfiniteQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '../../shared/api'

type Schemas = components['schemas']
export type Listing = Schemas['ListingResponse']
export type Revision = Schemas['ReviewedRevisionResponse']
export type Approval = Schemas['ReviewedApprovalResponse']
export type Reviewed = Schemas['ReviewedContentResponse']
export type Content = Reviewed['content']

/** One product of one brand. */
export interface ListingId {
  brandId: string
  productId: string
}

export const listingFilters = ['waiting', 'ending'] as const
export type ListingFilter = (typeof listingFilters)[number]

const listingsKey = ['listings'] as const

export const useListings = (filter: ListingFilter) =>
  useInfiniteQuery({
    queryKey: [...listingsKey, filter],
    queryFn: ({ signal, pageParam }) =>
      api.get('/api/v1/admin/listings', {
        // What waits is what the server lists without a filter.
        query: { Filter: filter === 'waiting' ? undefined : filter, Cursor: pageParam },
        signal,
      }),
    initialPageParam: undefined as string | undefined,
    getNextPageParam: (page) => page.nextCursor ?? undefined,
    refetchInterval: 60_000,
  })

/** Every version with its status. What was submitted in them is asked for one version at a time. */
export const listingQuery = ({ brandId, productId }: ListingId) =>
  queryOptions({
    queryKey: ['listing', brandId, productId],
    queryFn: ({ signal }) =>
      api.get('/api/v1/admin/brands/{brandId}/listings/{productId}', {
        path: { brandId, productId },
        signal,
      }),
  })

/** What was submitted never changes. The status in this answer does, so read that from the listing. */
export const contentQuery = ({ brandId, productId }: ListingId, revisionId: string) =>
  queryOptions({
    queryKey: ['listing-content', brandId, productId, revisionId],
    queryFn: ({ signal }) =>
      api.get('/api/v1/admin/brands/{brandId}/listings/{productId}/revisions/{revisionId}', {
        path: { brandId, productId, revisionId },
        signal,
      }),
    staleTime: Infinity,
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

/** Records a decision about a version. `onSaved` runs once the page shows the result. */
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
