import type { components } from '@origin/api-client'
import { queryOptions, type QueryClient } from '@tanstack/react-query'
import { api } from '../../shared/api'
import { listPublishedProducts } from '../../shared/published-products'

type Schemas = components['schemas']
export type Campaign = Schemas['CampaignResponse']
export type CampaignSummary = Schemas['CampaignSummary']
export type CampaignOptions = Schemas['CampaignOptionsResponse']
/** What the owner sees of a season. It never says which brands take part. */
export type Season = Schemas['JoinedSeasonResponse']
export type Problem = Schemas['CampaignProblem']
export type Decision = Schemas['CampaignDecisionResponse']

/** The first part of every key here, so that all of it can be dropped together. */
export const campaignsKey = ['campaigns'] as const

export const campaignsQuery = queryOptions({
  queryKey: [...campaignsKey, 'list'],
  queryFn: ({ signal }) => api.get('/api/v1/brand/campaigns', { signal }),
})

export const optionsQuery = queryOptions({
  queryKey: [...campaignsKey, 'options'],
  queryFn: ({ signal }) => api.get('/api/v1/brand/campaigns/options', { signal }),
})

export const campaignQuery = (id: string) =>
  queryOptions({
    queryKey: [...campaignsKey, 'one', id],
    queryFn: ({ signal }) => api.get('/api/v1/brand/campaigns/{id}', { path: { id }, signal }),
    // The form starts from what it is given first, so that must not be a copy from an earlier visit.
    gcTime: 0,
  })

/** What only the preview shows. */
export interface PreviewFacts {
  /** The public name and province of the brand. Null while visitors cannot see it. */
  facts: Schemas['PublicBrandFacts'] | null
  /** The tasting notes by product. */
  notes: Readonly<Record<string, string | null>>
}

export const previewQuery = queryOptions({
  queryKey: [...campaignsKey, 'preview'],
  queryFn: async ({ signal }): Promise<PreviewFacts> => {
    const [{ facts }, products] = await Promise.all([
      api.get('/api/v1/brand/verification/public-preview', { signal }),
      listPublishedProducts(signal),
    ])
    return { facts, notes: Object.fromEntries(products.map(({ id, notes }) => [id, notes])) }
  },
})

/** Shows the answer to a change at once. A read that started before the change must not replace it. */
export async function keepCampaign(client: QueryClient, campaign: Campaign) {
  const { queryKey } = campaignQuery(campaign.id)
  await client.cancelQueries({ queryKey })
  client.setQueryData(queryKey, campaign)
}

export const campaignImageUrl = (imageId: string) => `/api/v1/brand/campaigns/images/${imageId}`
