import { queryOptions, type QueryClient } from '@tanstack/react-query'
import { api } from '../../shared/api'
import { seasonQuery, type Season } from '../../shared/season'

export const seasonsQuery = queryOptions({
  queryKey: ['seasons'],
  queryFn: ({ signal }) => api.get('/api/v1/admin/seasons', { signal }),
})

/** Shows the answer to a change at once. A read still in flight could bring back what was there before. */
export async function keepSeason(client: QueryClient, season: Season) {
  const { queryKey } = seasonQuery(season.id)
  await client.cancelQueries({ queryKey })
  client.setQueryData(queryKey, season)
}
