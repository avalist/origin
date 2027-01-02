import 'server-only'
import type { components } from '@origin/api-client'
import { getApi } from '../../shared/api'
import { findExtra } from '../../shared/public-page'

export type Campaigns = components['schemas']['PublicCampaignsResponse']

/** What brands pay for now. The API picks anew each time. If it does not answer, there are no campaigns. */
export async function loadCampaigns(): Promise<Campaigns> {
  const api = await getApi()
  const [campaigns] = await findExtra(
    api.get('/api/v1/public/campaigns').then((answer) => [answer]),
  )
  return campaigns ?? { launches: [], featured: [], spotlight: null, season: null }
}
