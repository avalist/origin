import type { components } from '@origin/api-client'
import { queryOptions, useInfiniteQuery } from '@tanstack/react-query'
import { api } from '../../shared/api'

type Schemas = components['schemas']
export type Brand = Schemas['BrandResponse']
export type BrandDetail = Schemas['BrandDetailResponse']
export type OwnerInvitation = Schemas['OwnerInvitationResponse']

/** The first part of every brand key, so one invalidation refreshes the list and the brand. */
export const brandsKey = ['brands'] as const

export const useBrands = () =>
  useInfiniteQuery({
    queryKey: [...brandsKey, 'list'],
    queryFn: ({ signal, pageParam }) =>
      api.get('/api/v1/admin/brands', { query: { Cursor: pageParam }, signal }),
    initialPageParam: undefined as string | undefined,
    getNextPageParam: (page) => page.nextCursor ?? undefined,
  })

export const brandQuery = (id: string) =>
  queryOptions({
    queryKey: [...brandsKey, 'one', id],
    queryFn: ({ signal }) => api.get('/api/v1/admin/brands/{id}', { path: { id }, signal }),
    // An email on its way changes its status without anything being done here.
    refetchInterval: ({ state }) =>
      state.data?.ownerInvitations.some(({ emailStatus }) =>
        ['waiting', 'retrying'].includes(emailStatus ?? ''),
      )
        ? 5_000
        : false,
  })
