import { buttonVariants } from '@origin/ui'
import { ProductGrid } from '../../shared/ProductGrid'
import { BrewGuide, ProcessGuide } from './CoffeeGuides'
import type { loadHome, NewReleases } from './load-products'
import { Shops } from './Shops'
import { TastePicker } from './TastePicker'

/** @param newest Without any, the row is absent. So are the shops. */
export const HomePage = ({
  scenes,
  shops,
  products,
  newest,
}: Awaited<ReturnType<typeof loadHome>> & { newest: NewReleases['items'] }) => (
  <main
    id="content"
    tabIndex={-1}
    className="mx-auto max-w-[120rem] space-y-[clamp(5rem,10vw,9rem)] px-(--inset) pb-(--inset) outline-none"
  >
    <TastePicker scenes={scenes} />
    {shops.length > 0 && <Shops shops={shops} scenes={scenes} products={products} />}
    {newest.length > 0 && (
      <section aria-labelledby="newest-heading" className="px-(--pad)">
        <h2 id="newest-heading" className="mb-[clamp(1.5rem,3vw,2.5rem)] text-headline">
          มาใหม่
        </h2>
        {/* The home page shows no prices. */}
        <ProductGrid products={newest} showOffer={false} className="grid-cols-2 lg:grid-cols-4" />
        <a
          href="/new-releases"
          className={buttonVariants({ variant: 'quiet', className: 'mt-10' })}
        >
          ดูสินค้ามาใหม่ทั้งหมด
        </a>
      </section>
    )}
    <div className="space-y-(--inset)">
      <ProcessGuide />
      <BrewGuide />
    </div>
  </main>
)
