import type { CampaignProduct } from '@origin/storefront-view'
import { coverUrl } from '../../shared/ProductGrid'
import type { StageProduct } from './launches'

/** A product as the places for campaigns show it. */
export const toCampaignProduct = (
  product: StageProduct & { notes?: string | null },
): CampaignProduct => ({
  id: product.id,
  title: product.title,
  category: product.category,
  taste: product.primaryTaste,
  notes: product.notes,
  href: `/${product.slug}/products/${product.id}`,
  cover: coverUrl(product),
  brandName: product.brandName,
})
