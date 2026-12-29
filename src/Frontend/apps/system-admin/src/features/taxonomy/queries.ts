import type { components } from '@origin/api-client'
import { queryOptions, useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '../../shared/api'

export type Term = components['schemas']['TaxonomyTermResponse']

/** One list of terms, such as the origins of coffee. */
export interface TermList {
  category: string
  field: string
}

/** The first part of every key here, so that all of it can be dropped together. */
export const taxonomyKey = ['taxonomy'] as const

export const termsQuery = ({ category, field }: TermList) =>
  queryOptions({
    queryKey: [...taxonomyKey, category, field],
    queryFn: ({ signal }) =>
      api.get('/api/v1/admin/taxonomy', { query: { category, field }, signal }),
  })

/** Changes a term. `onSaved` runs once the list shows the result. */
export function useTermChange<Values>(
  list: TermList,
  send: (values: Values) => Promise<Term>,
  onSaved: (term: Term) => void,
) {
  const client = useQueryClient()
  const { queryKey } = termsQuery(list)
  // A first read still in flight would be reused, so it is cancelled.
  const refresh = async () => {
    await client.cancelQueries({ queryKey })
    await client.invalidateQueries({ queryKey })
  }
  return useMutation({
    mutationFn: send,
    onSuccess: async (term) => {
      await refresh()
      onSaved(term)
    },
    // Someone else may have changed it first, or this was saved although no answer arrived.
    onError: refresh,
  })
}
