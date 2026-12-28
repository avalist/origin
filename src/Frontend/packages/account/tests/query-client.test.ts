import { ApiConnectionError } from '@origin/api-client'
import { expect, test, vi } from 'vitest'
import { createQueryClient } from '../src/query-client'

test('a mutation is sent once, even after a transient failure', async () => {
  const send = vi.fn().mockRejectedValue(new ApiConnectionError('network'))
  const client = createQueryClient()
  const mutation = client.getMutationCache().build(client, { mutationFn: send })

  await expect(mutation.execute(undefined)).rejects.toThrow(ApiConnectionError)
  expect(send).toHaveBeenCalledTimes(1)
})

test('a read retries twice after a transient failure, and not after other failures', async () => {
  const read = (error: Error) => {
    const queryFn = vi.fn().mockRejectedValue(error)
    const client = createQueryClient()
    return client
      .query({ queryKey: ['read'], queryFn, retryDelay: 0 })
      .catch(() => queryFn.mock.calls.length)
  }
  expect(await read(new ApiConnectionError('network'))).toBe(3)
  expect(await read(new ApiConnectionError('timeout'))).toBe(1)
})
