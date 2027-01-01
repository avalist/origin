import 'server-only'
import type { components } from '@origin/api-client'
import { getApi } from '../../shared/api'
import { coverUrl } from '../../shared/ProductGrid'
import { findExtra } from '../../shared/public-page'
import { featured, season, spotlight, type CampaignProduct } from '../../shared/sample-campaigns'

export type Campaigns = Awaited<ReturnType<typeof loadCampaigns>>

/** The products of each campaign. One that cannot be opened now is left out, so that no campaign leads nowhere. */
export async function loadCampaigns() {
  // The visitor has not opened these products yet.
  const api = await getApi({ isAhead: true })
  const load = async (products: readonly CampaignProduct[]) =>
    (
      await Promise.all(
        products.map(({ slug, productId }) =>
          findExtra(
            api
              .get('/api/v1/public/shops/{slug}/products/{productId}', {
                path: { slug, productId },
              })
              .then((answer) => [answer]),
          ),
        ),
      )
    )
      .flat()
      .map(toProduct)
  const [featuredProducts, spotlightProducts, seasonProducts] = await Promise.all([
    load(featured),
    load(spotlight.products),
    load(season.products),
  ])
  return {
    featured: featuredProducts,
    spotlight: spotlightProducts,
    season: seasonProducts,
  }
}

const toProduct = ({
  brandId,
  slug,
  seller,
  storefrontShown,
  product,
}: components['schemas']['PublicProductResponse']) => ({
  id: product.id,
  title: product.title,
  category: product.category,
  taste: product.primaryTaste,
  notes: product.notes,
  href: `/${slug}/products/${product.id}`,
  cover: coverUrl({ ...product, brandId }),
  brandName: seller.publicName,
  brand: {
    slug,
    name: seller.publicName,
    province: seller.province,
    /** Null while the brand has no page. */
    href: storefrontShown ? `/${slug}` : null,
  },
})
