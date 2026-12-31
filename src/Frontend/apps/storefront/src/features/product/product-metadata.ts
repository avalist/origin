import type { Metadata } from 'next'
import { pageMetadata } from '../../shared/public-page'
import { productImageUrl, type ProductAnswer } from './load-product'

/** What search engines and link previews read about a product. */
export function productMetadata(answer: ProductAnswer): Metadata {
  const { product, seller } = answer
  return pageMetadata({
    title: `${product.title} จาก ${seller.publicName}`,
    description: product.description,
    imageUrl: productImageUrl(answer, product.coverImageId),
  })
}
