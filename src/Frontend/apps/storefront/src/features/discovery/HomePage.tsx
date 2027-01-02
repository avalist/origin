import { SeasonalCollection, Spotlight } from '@origin/storefront-view'
import { buttonVariants } from '@origin/ui'
import { formatDay } from '../../shared/day'
import { ProductGrid } from '../../shared/ProductGrid'
import { shopImageUrl } from '../../shared/shop-image-url'
import { toCampaignProduct } from './campaign-product'
import { FeaturedProducts } from './FeaturedProducts'
import type { Launch } from './launches'
import { LaunchWeek } from './LaunchWeek'
import type { Campaigns } from './load-campaigns'
import type { HomeShop, NewReleases, TasteScene } from './load-products'
import { Shops } from './Shops'
import { BrewGuide, TasteGuide } from './TasteGuides'
import { TastePicker } from './TastePicker'

/** How many of the newest products stand in the row, and how many normal launches make the row unnecessary. */
const rowLength = 4

/**
 * What brands pay for stands in places of its own, each with its label. It never changes the normal lists.
 *
 * @param newest Newest first. In a quiet week, a row shows those that are not on the stage above. In others the stage is
 * enough. Days that brands pay for do not count, so that they never take the row away. Shops and campaigns are absent
 * without any.
 */
export const HomePage = ({
  scenes,
  shops,
  shopTotal,
  days,
  newest,
  campaigns,
}: {
  scenes: readonly TasteScene[]
  shops: readonly HomeShop[]
  shopTotal: number
  days: readonly Launch[]
  newest: NewReleases['items']
  campaigns: Campaigns
}) => {
  const { featured, spotlight, season } = campaigns
  const [spotlit] = spotlight?.products ?? []
  const launched = days.flatMap(({ product }) => product?.id ?? [])
  const row =
    days.filter(({ product, isSponsored }) => product && !isSponsored).length < rowLength
      ? newest.filter(({ id }) => !launched.includes(id)).slice(0, rowLength)
      : []
  return (
    <main
      id="content"
      tabIndex={-1}
      className="mx-auto max-w-[120rem] space-y-[clamp(4rem,7vw,6.5rem)] px-(--inset) pb-[clamp(4rem,7vw,6.5rem)] outline-none"
    >
      {/* Panels that follow each other are as close as the edge of the screen. */}
      <div className="space-y-(--inset)">
        <LaunchWeek days={days} />
        <div className="taste-zone space-y-(--inset)">
          <TastePicker scenes={scenes} />
          {featured.length > 0 && <FeaturedProducts products={featured} />}
        </div>
      </div>
      {spotlight && spotlit && (
        <Spotlight
          // Its image is on the page of the shop, so that page can be opened.
          brand={{ ...spotlight.brand, href: `/${spotlight.brand.slug}` }}
          image={{ src: shopImageUrl(spotlit, spotlight.imageId), alt: spotlight.imageAlt }}
          text={spotlight.text}
          products={spotlight.products.map(toCampaignProduct)}
        />
      )}
      {row.length > 0 && (
        <section aria-labelledby="newest-heading" className="px-(--pad)">
          <h2 id="newest-heading" className="mb-[clamp(1.5rem,3vw,2.5rem)] text-headline">
            มาใหม่จากทุกแบรนด์
          </h2>
          {/* The home page shows no prices. */}
          <ProductGrid products={row} showOffer={false} className="grid-cols-2 lg:grid-cols-4" />
          <a
            href="/new-releases"
            className={buttonVariants({ variant: 'quiet', className: 'mt-10' })}
          >
            ดูสินค้ามาใหม่ทั้งหมด
          </a>
        </section>
      )}
      {season && (
        <SeasonalCollection
          name={season.name}
          text={season.text}
          lastDay={formatDay(season.lastDay)}
          products={season.products.map(toCampaignProduct)}
        />
      )}
      {shops.length > 0 && <Shops shops={shops} shopTotal={shopTotal} />}
      <TasteGuide />
      <BrewGuide />
    </main>
  )
}
