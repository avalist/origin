import type { components } from '@origin/api-client'
import { queryOptions } from '@tanstack/react-query'
import { api } from './api'

export type Enforcement = components['schemas']['EnforcementResponse']

/** Every action about a brand, its products and its storefront, newest first. */
export const enforcementQuery = (brandId: string) =>
  queryOptions({
    queryKey: ['enforcement', brandId],
    queryFn: ({ signal }) =>
      api.get('/api/v1/admin/brands/{id}/enforcement', { path: { id: brandId }, signal }),
  })

/** Whether the action hides its target now. A warning never does. */
export const isActive = ({ kind, liftedAt }: Enforcement) => kind !== 'warning' && !liftedAt
