import { Spotlight } from '@origin/storefront-view'
import { buttonVariants } from '@origin/ui'
import { ProductGrid } from '../../shared/ProductGrid'
import { spotlight } from '../../shared/sample-campaigns'
import { FeaturedProducts } from './FeaturedProducts'
import type { Launch } from './launches'
import { LaunchWeek } from './LaunchWeek'
import type { Campaigns } from './load-campaigns'
import type { HomeShop, NewReleases, TasteScene } from './load-products'
import { SeasonalCollection } from './SeasonalCollection'
import { Shops } from './Shops'
import { BrewGuide, TasteGuide } from './TasteGuides'
import { TastePicker } from './TastePicker'

/** How many of the newest products stand in the row, and how many launches make the row unnecessary. */
const rowLength = 4

/**
 * What brands pay for stands in places of its own, each with its label. It never changes the normal lists.
 *
 * @param newest Newest first. In a quiet week, a row shows those that are not on the stage above. In others the stage is
 * enough. Shops and campaigns are absent without any.
 */
export const HomePage = ({
  scenes,
  shops,
  shopTotal,
  days,
  newest,
  campaigns,
  now,
}: {
  scenes: readonly TasteScene[]
  shops: readonly HomeShop[]
  shopTotal: number
  days: readonly Launch[]
  newest: NewReleases['items']
  campaigns: Campaigns
  now: Date
}) => {
  const [spotlit] = campaigns.spotlight
  const launched = days.flatMap(({ product }) => product?.id ?? [])
  const row =
    launched.length < rowLength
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
          {campaigns.featured.length > 0 && <FeaturedProducts products={campaigns.featured} />}
        </div>
      </div>
      {spotlit && (
        <Spotlight
          brand={spotlit.brand}
          image={spotlight.image}
          text={spotlight.text}
          products={campaigns.spotlight}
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
      {campaigns.season.length > 0 && <SeasonalCollection products={campaigns.season} now={now} />}
      {shops.length > 0 && <Shops shops={shops} shopTotal={shopTotal} />}
      <TasteGuide />
      <BrewGuide />
    </main>
  )
}
