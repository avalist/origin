import type { Metadata } from 'next'
import { notFound } from 'next/navigation'
import { loadNewReleases } from '../../features/discovery/load-products'
import { NewReleasesPage } from '../../features/discovery/NewReleasesPage'
import { readPage, type SearchParams } from '../../features/discovery/product-query'

export const metadata: Metadata = { title: 'มาใหม่' }

// Do not add a cache, loading.tsx or Suspense here. A product can be hidden at any moment, and the next request must
// not show or count it.
export default async function Page({ searchParams }: { searchParams: Promise<SearchParams> }) {
  const page = readPage(await searchParams)
  // The API would refuse these.
  if (page < 1 || page > 500) notFound()
  return <NewReleasesPage releases={await loadNewReleases(page)} />
}
