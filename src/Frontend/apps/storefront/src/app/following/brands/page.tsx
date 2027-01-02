import type { Metadata } from 'next'
import { readPage } from '../../../features/discovery/product-query'
import { FollowsPage } from '../../../features/saved/FollowsPage'
import { loadFollows } from '../../../features/saved/load-saved'

export const metadata: Metadata = { title: 'ร้านที่ติดตาม' }

// Do not add a cache, loading.tsx or Suspense here. A brand can be hidden at any moment, and nobody else may see this.
export default async function Page({ searchParams }: PageProps<'/following/brands'>) {
  const params = await searchParams
  return <FollowsPage follows={await loadFollows(readPage(params))} problem={params.problem} />
}
