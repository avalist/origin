import type { Metadata } from 'next'
import { FeedPage } from '../../features/saved/FeedPage'
import { loadFeed } from '../../features/saved/load-saved'

export const metadata: Metadata = { title: 'ที่ติดตาม' }

// Do not add a cache, loading.tsx or Suspense here. Anything in it can be hidden at any moment, and nobody else may see
// this.
export default async function Page({ searchParams }: PageProps<'/following'>) {
  const { before } = await searchParams
  const place = Array.isArray(before) ? before[0] : before
  return <FeedPage feed={await loadFeed(place)} isOlder={Boolean(place)} />
}
