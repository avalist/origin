import type { Metadata } from 'next'
import { loadProduct, loadRelated } from '../../../../features/product/load-product'
import { productMetadata } from '../../../../features/product/product-metadata'
import { ProductPage } from '../../../../features/product/ProductPage'
import { loadSavedState } from '../../../../shared/load-saved-state'

interface Props {
  params: Promise<{ shop: string; productId: string }>
  searchParams: Promise<{ channel?: string | string[]; problem?: string | string[] }>
}

// Do not add a cache, loading.tsx or Suspense here. A product can be hidden at any moment, and the next request must
// get the 404 page.
export async function generateMetadata({ params }: Props): Promise<Metadata> {
  const { shop, productId } = await params
  return productMetadata(await loadProduct(shop, productId))
}

export default async function Page({ params, searchParams }: Props) {
  const { shop, productId } = await params
  const { channel, problem } = await searchParams
  const [answer, related, saved] = await Promise.all([
    loadProduct(shop, productId),
    loadRelated(shop, productId),
    loadProduct(shop, productId).then(({ brandId }) => loadSavedState(brandId, productId)),
  ])
  return (
    <ProductPage
      answer={answer}
      related={related}
      saved={saved}
      problem={problem}
      isChannelClosed={channel === 'closed'}
    />
  )
}
