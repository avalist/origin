import type { components } from '@origin/api-client'
import { queryOptions, useInfiniteQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '../../shared/api'

type Schemas = components['schemas']
export type Verification = Schemas['BrandVerificationResponse']
export type Submission = Schemas['ReviewedSubmissionResponse']
export type Approval = Schemas['SubmissionApprovalResponse']
export type Details = Schemas['SubmissionDetails']
export type EvidenceDocument = Schemas['DocumentResponse']
export type Channel = Schemas['BrandChannelResponse']
export type PublicFacts = Schemas['PublicBrandFacts']

export const reviewFilters = ['waiting', 'agreement_missing', 'approval_ending'] as const
export type ReviewFilter = (typeof reviewFilters)[number]

const reviewsKey = ['reviews'] as const

export const useReviews = (filter: ReviewFilter) =>
  useInfiniteQuery({
    queryKey: [...reviewsKey, filter],
    queryFn: ({ signal, pageParam }) =>
      api.get('/api/v1/admin/reviews', {
        // What waits is what the server lists without a filter.
        query: { Filter: filter === 'waiting' ? undefined : filter, Cursor: pageParam },
        signal,
      }),
    initialPageParam: undefined as string | undefined,
    getNextPageParam: (page) => page.nextCursor ?? undefined,
    refetchInterval: 60_000,
  })

/** The first part of the preview's key too, so one invalidation refreshes both. */
const verificationKey = (brandId: string) => ['verification', brandId] as const

export const verificationQuery = (brandId: string) =>
  queryOptions({
    queryKey: verificationKey(brandId),
    queryFn: ({ signal }) =>
      api.get('/api/v1/admin/brands/{id}/verification', { path: { id: brandId }, signal }),
  })

export const previewQuery = (brandId: string) =>
  queryOptions({
    queryKey: [...verificationKey(brandId), 'preview'],
    queryFn: ({ signal }) =>
      api.get('/api/v1/admin/brands/{id}/public-preview', { path: { id: brandId }, signal }),
  })

/** Records a decision about a brand. `onSaved` runs once the page shows the result. */
export function useDecision<Values>(
  brandId: string,
  send: (values: Values) => Promise<unknown>,
  onSaved: (values: Values) => void,
) {
  const client = useQueryClient()
  const refresh = () =>
    Promise.all([
      client.invalidateQueries({ queryKey: verificationKey(brandId) }),
      client.invalidateQueries({ queryKey: reviewsKey }),
    ])
  return useMutation({
    mutationFn: send,
    onSuccess: async (_, values) => {
      await refresh()
      onSaved(values)
    },
    // Someone else may have decided first, or this was saved although no answer arrived.
    onError: refresh,
  })
}
