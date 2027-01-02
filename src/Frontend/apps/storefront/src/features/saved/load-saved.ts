import 'server-only'
import { ProblemDetailsError, type components } from '@origin/api-client'
import { notFound, redirect } from 'next/navigation'
import { signInFrom, type AccountPage } from '../../shared/account-pages'
import { getApi } from '../../shared/api'

type Schemas = components['schemas']
export type Favorites = Schemas['FavoritesResponse']
export type Follows = Schemas['FollowsResponse']
export type Feed = Schemas['FeedResponse']

export const loadFavorites = async (page: number): Promise<Favorites> =>
  forConsumer('/favorites', (await getApi()).get('/api/v1/consumer/favorites', { query: { page } }))

export const loadFollows = async (page: number): Promise<Follows> =>
  forConsumer(
    '/following/brands',
    (await getApi()).get('/api/v1/consumer/follows', { query: { page } }),
  )

/** @param before Where the page before ended. */
export const loadFeed = async (before?: string): Promise<Feed> =>
  forConsumer('/following', (await getApi()).get('/api/v1/consumer/feed', { query: { before } }))

/** Leads a guest to signing in, and from there back to the page. */
async function forConsumer<T>(page: AccountPage, answer: Promise<T>): Promise<T> {
  try {
    return await answer
  } catch (error) {
    if (error instanceof ProblemDetailsError) {
      if (error.status === 401) redirect(signInFrom(page))
      // A page number or a place in the feed that somebody changed in the address.
      if (error.status === 400) notFound()
    }
    throw error
  }
}
