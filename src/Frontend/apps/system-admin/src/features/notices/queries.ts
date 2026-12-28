import type { components } from '@origin/api-client'
import { useInfiniteQuery } from '@tanstack/react-query'
import { api } from '../../shared/api'

export type Notice = components['schemas']['NoticeResponse']

export const noticesKey = ['notices'] as const

export const useNotices = () =>
  useInfiniteQuery({
    queryKey: noticesKey,
    queryFn: ({ signal, pageParam }) =>
      api.get('/api/v1/admin/notices', { query: { Cursor: pageParam }, signal }),
    initialPageParam: undefined as string | undefined,
    getNextPageParam: (page) => page.nextCursor ?? undefined,
    refetchInterval: 60_000,
  })

/** Unread notices among those that are loaded. There may be older ones, which the server does not count. */
export const useUnreadNotices = () =>
  useNotices().data?.pages.flatMap((page) => page.items.filter(({ readAt }) => !readAt))
