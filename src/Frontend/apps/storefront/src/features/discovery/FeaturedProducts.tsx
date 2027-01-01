import { FeaturedPlate } from '@origin/storefront-view'
import { toCampaignProduct } from './campaign-product'
import type { Campaigns } from './load-campaigns'

/** One paid product for each taste, apart from the normal products. CSS shows the one of the taste chosen above it. */
export const FeaturedProducts = ({ products }: { products: Campaigns['featured'] }) => (
  <section aria-label="สินค้าสปอนเซอร์ในรสที่เลือก">
    {products.map((product) => (
      <FeaturedPlate key={product.id} product={toCampaignProduct(product)} />
    ))}
  </section>
)
