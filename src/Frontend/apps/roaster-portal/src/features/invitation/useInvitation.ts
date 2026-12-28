import { useQuery } from '@tanstack/react-query'
import { api } from '../../shared/api'

/** What the link invites to. Not repeated on focus or failure, because the server limits how often one may ask. */
export const useInvitation = (token: string | undefined) =>
  useQuery({
    queryKey: ['invitation', token],
    queryFn: ({ signal }) =>
      api.post('/api/v1/brand/invitations/open', { body: { token: token! }, signal }),
    enabled: !!token,
    retry: false,
    staleTime: Infinity,
    gcTime: 0,
  })
