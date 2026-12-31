import { useMutation, useQueryClient } from '@tanstack/react-query'
import { enforcementQuery } from '../../shared/enforcement'

/** Takes or lifts an action. `onSaved` runs once the page shows the result. */
export function useEnforcement<Values>(
  brandId: string,
  send: (values: Values) => Promise<unknown>,
  onSaved: (values: Values) => void,
) {
  const client = useQueryClient()
  const refresh = () => client.invalidateQueries({ queryKey: enforcementQuery(brandId).queryKey })
  return useMutation({
    mutationFn: send,
    onSuccess: async (_, values) => {
      await refresh()
      onSaved(values)
    },
    // Someone else may have been first, or this was saved although no answer arrived.
    onError: refresh,
  })
}
