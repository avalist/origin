import { ProblemDetailsError, type components } from '@origin/api-client'
import { infiniteQueryOptions, queryOptions, useQueryClient } from '@tanstack/react-query'
import { useEffect } from 'react'
import { accessKey } from '../../shared/access'
import { api } from '../../shared/api'

type Schemas = components['schemas']
export type Draft = Schemas['DraftResponse']
export type Replacement = Schemas['ProductReplacement']
export type ProductSummary = Schemas['ProductSummary']
export type ProductOptions = Schemas['ProductOptions']
export type Term = Schemas['TaxonomyTermResponse']

/** The first part of every key here, so that all of it can be dropped together. */
const productsKey = ['products'] as const
const pageSize = 20

export const productsQuery = infiniteQueryOptions({
  queryKey: [...productsKey, 'list'],
  queryFn: ({ signal, pageParam }) =>
    api.get('/api/v1/brand/products', { query: { offset: pageParam, limit: pageSize }, signal }),
  initialPageParam: 0,
  getNextPageParam: (page, _, offset) => (page.length < pageSize ? undefined : offset + pageSize),
})

export const optionsQuery = queryOptions({
  queryKey: [...productsKey, 'options'],
  queryFn: ({ signal }) => api.get('/api/v1/brand/products/options', { signal }),
})

export const draftQuery = (id: string) =>
  queryOptions({
    queryKey: [...productsKey, 'draft', id],
    queryFn: ({ signal }) => api.get('/api/v1/brand/products/{id}', { path: { id }, signal }),
  })

/** An image never changes. It is private, so it is forgotten once it is no longer on the screen. */
export const imageQuery = (id: string, imageId: string) =>
  queryOptions({
    queryKey: [...productsKey, 'image', id, imageId],
    queryFn: async ({ signal }) => {
      const { content } = await api.download('/api/v1/brand/products/{id}/images/{imageId}', {
        path: { id, imageId },
        signal,
      })
      return content
    },
    staleTime: Infinity,
    gcTime: 0,
  })

/**
 * True when the server no longer lets this person see what was asked for. What was read before must then leave the
 * screen, and the copies kept from other pages are dropped.
 */
export function useLostAccess(error: Error | null) {
  const client = useQueryClient()
  const status = error instanceof ProblemDetailsError ? error.status : undefined
  const isLost = status === 403 || status === 404
  useEffect(() => {
    if (!isLost) return
    client.removeQueries({ queryKey: productsKey, type: 'inactive' })
    void client.invalidateQueries({ queryKey: accessKey })
  }, [client, isLost])
  return isLost
}
