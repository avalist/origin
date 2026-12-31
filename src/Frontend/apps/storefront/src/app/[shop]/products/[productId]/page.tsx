import type { Metadata } from 'next'
import { loadProduct } from '../../../../features/product/load-product'
import { productMetadata } from '../../../../features/product/product-metadata'
import { ProductPage } from '../../../../features/product/ProductPage'

interface Props {
  params: Promise<{ shop: string; productId: string }>
  searchParams: Promise<{ channel?: string | string[] }>
}

// Do not add a cache, loading.tsx or Suspense here. A product can be hidden at any moment, and the next request must
// get the 404 page.
export async function generateMetadata({ params }: Props): Promise<Metadata> {
  const { shop, productId } = await params
  return productMetadata(await loadProduct(shop, productId))
}

export default async function Page({ params, searchParams }: Props) {
  const { shop, productId } = await params
  const answer = await loadProduct(shop, productId)
  return <ProductPage answer={answer} isChannelClosed={(await searchParams).channel === 'closed'} />
}
