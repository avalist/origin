import type { components } from '@origin/api-client'
import { queryOptions } from '@tanstack/react-query'
import { api } from '../../shared/api'

export type Channel = components['schemas']['ChannelResponse']

export const channelsQuery = queryOptions({
  queryKey: ['channels'],
  queryFn: ({ signal }) => api.get('/api/v1/brand/channels', { signal }),
})
