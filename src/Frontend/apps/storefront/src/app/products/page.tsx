import type { Metadata } from 'next'
import { findProducts } from '../../features/discovery/load-products'
import { readProductQuery, type SearchParams } from '../../features/discovery/product-query'
import { ProductListPage } from '../../features/discovery/ProductListPage'

// What a visitor searches for can be personal, so it must not get into the title.
export const metadata: Metadata = { title: 'สินค้าทั้งหมด' }

// Do not add a cache, loading.tsx or Suspense here. A product can be hidden at any moment, and the next request must
// not show or count it.
export default async function Page({ searchParams }: { searchParams: Promise<SearchParams> }) {
  const query = readProductQuery(await searchParams)
  return <ProductListPage query={query} answer={await findProducts(query)} />
}
