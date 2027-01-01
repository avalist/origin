import type { Metadata } from 'next'
import { notFound } from 'next/navigation'
import { BrandListPage } from '../../features/discovery/BrandListPage'
import { loadBrands } from '../../features/discovery/load-products'
import {
  readPage,
  readProductQuery,
  type SearchParams,
} from '../../features/discovery/product-query'

export const metadata: Metadata = { title: 'แบรนด์ทั้งหมด' }

// Do not add a cache, loading.tsx or Suspense here. A brand can be hidden at any moment, and the next request must not
// show or count it.
export default async function Page({ searchParams }: { searchParams: Promise<SearchParams> }) {
  const params = await searchParams
  const page = readPage(params)
  if (page < 1) notFound()
  const { category } = readProductQuery(params)
  return <BrandListPage category={category} list={await loadBrands(page, category)} />
}
