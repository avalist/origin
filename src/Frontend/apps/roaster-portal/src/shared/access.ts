import { useQuery } from '@tanstack/react-query'
import { api } from './api'

export const accessKey = ['access'] as const

/** The caller's brand, role and rights, as the server sees them now. */
export const useAccess = () =>
  useQuery({
    queryKey: accessKey,
    queryFn: ({ signal }) => api.get('/api/v1/brand/access', { signal }),
  })
