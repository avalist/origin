import type { Metadata } from 'next'
import { readPage } from '../../features/discovery/product-query'
import { FavoritesPage } from '../../features/saved/FavoritesPage'
import { loadFavorites } from '../../features/saved/load-saved'

export const metadata: Metadata = { title: 'สินค้าที่บันทึก' }

// Do not add a cache, loading.tsx or Suspense here. A product can be hidden at any moment, and nobody else may see this.
export default async function Page({ searchParams }: PageProps<'/favorites'>) {
  const params = await searchParams
  return (
    <FavoritesPage favorites={await loadFavorites(readPage(params))} problem={params.problem} />
  )
}
