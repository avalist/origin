import type { components } from '@origin/api-client'
import { useInfiniteQuery } from '@tanstack/react-query'
import { api } from '../../shared/api'

export type FailedWork = components['schemas']['FailedWorkResponse']

export const failedWorkKey = ['failed-work'] as const

export const useFailedWork = () =>
  useInfiniteQuery({
    queryKey: failedWorkKey,
    queryFn: ({ signal, pageParam }) =>
      api.get('/api/v1/admin/failed-work', { query: { Cursor: pageParam }, signal }),
    initialPageParam: undefined as string | undefined,
    getNextPageParam: (page) => page.nextCursor ?? undefined,
    refetchInterval: 60_000,
  })
