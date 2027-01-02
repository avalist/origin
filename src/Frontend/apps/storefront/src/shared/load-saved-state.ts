import 'server-only'
import { ProblemDetailsError, type components } from '@origin/api-client'
import { cookies } from 'next/headers'
import { getApi } from './api'
import { sessionCookie } from './consumer-cookies'
import { findExtra } from './public-page'

/** What the buttons of a page offer. A guest has saved nothing. */
export type SavedState = components['schemas']['SavedStateResponse'] & { isGuest: boolean }

const guest: SavedState = { isGuest: true, follows: false, isFavorite: false }

/** Undefined if the API fails. The page must also work without its buttons, so it waits only briefly. */
export async function loadSavedState(
  brandId: string,
  productId?: string,
): Promise<SavedState | undefined> {
  if (!(await cookies()).has(sessionCookie)) return guest
  const api = await getApi()
  const state = api
    .get('/api/v1/consumer/saved/state', { query: { brandId, productId }, timeoutMs: 1_000 })
    .then(
      (saved): SavedState[] => [{ ...saved, isGuest: false }],
      (error: unknown) => {
        // The session ended, and its cookie is still here.
        if (error instanceof ProblemDetailsError && error.status === 401) return [guest]
        throw error
      },
    )
  return (await findExtra(state))[0]
}
