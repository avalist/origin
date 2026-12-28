import type { components } from '@origin/api-client'
import { queryOptions, useInfiniteQuery } from '@tanstack/react-query'
import { api } from '../../shared/api'

type Schemas = components['schemas']
export type Controls = Schemas['StageControlsResponse']
export type ActivityControl = Schemas['ActivityControlResponse']
export type BrandControl = Schemas['BrandControlResponse']
export type Change = Schemas['StageHistoryResponse']

/** Also the first part of every history key, so one invalidation refreshes the whole screen. */
export const stageControlsKey = ['stage-controls'] as const

export const controlsQuery = queryOptions({
  queryKey: [...stageControlsKey, 'list'],
  queryFn: ({ signal }) => api.get('/api/v1/admin/stage-controls', { signal }),
  refetchInterval: 60_000,
})

export const useHistory = (activity: string) =>
  useInfiniteQuery({
    queryKey: [...stageControlsKey, 'history', activity],
    queryFn: ({ signal, pageParam }) =>
      api.get('/api/v1/admin/stage-controls/{activity}/history', {
        path: { activity },
        query: { Cursor: pageParam, Limit: 20 },
        signal,
      }),
    initialPageParam: undefined as string | undefined,
    getNextPageParam: (page) => page.nextCursor ?? undefined,
    refetchInterval: 60_000,
  })
