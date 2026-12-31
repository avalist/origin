import type { Metadata } from 'next'
import { loadShop } from '../../features/shop/load-shop'
import { shopMetadata } from '../../features/shop/shop-metadata'
import { ShopPage } from '../../features/shop/ShopPage'

interface Props {
  params: Promise<{ shop: string }>
  searchParams: Promise<{ channel?: string | string[] }>
}

// Do not add a cache, loading.tsx or Suspense here. A shop can be hidden at any moment, and the next request must
// get the 404 page.
export async function generateMetadata({ params }: Props): Promise<Metadata> {
  return shopMetadata(await loadShop((await params).shop))
}

export default async function Page({ params, searchParams }: Props) {
  const shop = await loadShop((await params).shop)
  return <ShopPage shop={shop} isChannelClosed={(await searchParams).channel === 'closed'} />
}
