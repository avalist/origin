import type { components } from '@origin/api-client'
import { queryOptions } from '@tanstack/react-query'
import { api } from '../../shared/api'

export type Member = components['schemas']['TeamMemberResponse']
export type Invitation = components['schemas']['TeamInvitationResponse']

export const teamQuery = queryOptions({
  queryKey: ['team'],
  queryFn: ({ signal }) => api.get('/api/v1/brand/team', { signal }),
  // An email on its way changes its status without anything being done here.
  refetchInterval: ({ state }) =>
    state.data?.invitations.some(({ emailStatus }) => ['waiting', 'retrying'].includes(emailStatus))
      ? 5_000
      : false,
})
