import type { components } from '@origin/api-client'
import { queryOptions, useInfiniteQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '../../shared/api'

type Schemas = components['schemas']
export type Campaign = Schemas['ReviewedCampaignResponse']
export type Problem = Schemas['CampaignProblem']
export type DecisionInput = Schemas['CampaignDecisionInput']

/** One request of one brand. */
export interface CampaignId {
  brandId: string
  id: string
}

export const campaignFilters = ['submitted', 'outdated', 'approved'] as const
export type CampaignFilter = (typeof campaignFilters)[number]

const campaignsKey = ['campaigns'] as const

/** With `seasonId` only the requests for that season. */
export const useCampaigns = (filter: CampaignFilter, seasonId?: string) =>
  useInfiniteQuery({
    queryKey: [...campaignsKey, filter, seasonId],
    queryFn: ({ signal, pageParam }) =>
      api.get('/api/v1/admin/campaigns', {
        // What waits is what the server lists without a filter.
        query: {
          Filter: filter === 'submitted' ? undefined : filter,
          SeasonId: seasonId,
          Cursor: pageParam,
        },
        signal,
      }),
    initialPageParam: undefined as string | undefined,
    getNextPageParam: (page) => page.nextCursor ?? undefined,
    refetchInterval: 60_000,
  })

export const campaignQuery = ({ brandId, id }: CampaignId) =>
  queryOptions({
    queryKey: ['campaign', brandId, id],
    queryFn: ({ signal }) =>
      api.get('/api/v1/admin/brands/{brandId}/campaigns/{id}', { path: { brandId, id }, signal }),
  })

const addressOf = ({ brandId, id }: CampaignId) => `/api/v1/admin/brands/${brandId}/campaigns/${id}`

export const imageUrl = (campaign: CampaignId) => `${addressOf(campaign)}/image`

/** The server ignores the version. It makes the browser load the cover again once the product has a newer one. */
export const coverUrl = (campaign: CampaignId, productId: string, revisionId: string) =>
  `${addressOf(campaign)}/products/${productId}/cover?revision=${revisionId}`

/** Records a decision. `onSaved` runs once the page shows the result. */
export function useCampaignDecision<Values>(
  id: CampaignId,
  toBody: (values: Values) => DecisionInput,
  onSaved: (values: Values) => void,
) {
  const client = useQueryClient()
  const refresh = () =>
    Promise.all([
      client.invalidateQueries({ queryKey: campaignQuery(id).queryKey }),
      client.invalidateQueries({ queryKey: campaignsKey }),
    ])
  return useMutation({
    mutationFn: (values: Values) =>
      api.post('/api/v1/admin/brands/{brandId}/campaigns/{id}/decide', {
        path: { brandId: id.brandId, id: id.id },
        body: toBody(values),
      }),
    onSuccess: async (_, values) => {
      await refresh()
      onSaved(values)
    },
    // The page then shows what changed, or what keeps it from being approved.
    onError: refresh,
  })
}
