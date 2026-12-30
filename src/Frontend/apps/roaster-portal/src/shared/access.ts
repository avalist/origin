import { ProblemDetailsError } from '@origin/api-client'
import { useQuery, useQueryClient, type QueryKey } from '@tanstack/react-query'
import { useEffect } from 'react'
import { api } from './api'

export const accessKey = ['access'] as const

/** The caller's brand, role and rights, as the server sees them now. */
export const useAccess = () =>
  useQuery({
    queryKey: accessKey,
    queryFn: ({ signal }) => api.get('/api/v1/brand/access', { signal }),
  })

/**
 * True when the server no longer lets this person see what was asked for. What was read before must then leave the
 * screen, and the copies under `key` kept from other pages are dropped. Give a key that stays the same.
 */
export function useLostAccess(error: Error | null, key: QueryKey) {
  const client = useQueryClient()
  const status = error instanceof ProblemDetailsError ? error.status : undefined
  const isLost = status === 403 || status === 404
  useEffect(() => {
    if (!isLost) return
    client.removeQueries({ queryKey: key, type: 'inactive' })
    void client.invalidateQueries({ queryKey: accessKey })
  }, [client, isLost, key])
  return isLost
}
