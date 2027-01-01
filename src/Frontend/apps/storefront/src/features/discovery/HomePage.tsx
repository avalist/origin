import { tasteName } from '@origin/storefront-view'
import { ProductGrid } from '../../shared/ProductGrid'
import type { NewReleases } from './load-products'

const tastes = ['fresh', 'sweet', 'smooth', 'intense']

/** @param newest Without any, the row is absent. */
export const HomePage = ({ newest }: { newest: NewReleases['items'] }) => (
  <main
    id="content"
    tabIndex={-1}
    className="mx-auto max-w-[90rem] p-[clamp(0.5rem,1.2vw,1rem)] outline-none"
  >
    <h1 className="px-[clamp(0.75rem,4vw,4rem)] pt-4 pb-6">วันนี้อยากได้รสไหน</h1>
    <ul aria-label="รส" className="grid grid-cols-2 overflow-clip rounded-panel">
      {tastes.map((taste) => (
        <li key={taste} data-taste={taste} className="taste-plate">
          <a
            href={`/products?taste=${taste}`}
            className="flex min-h-[clamp(11rem,26vw,22rem)] items-start px-[clamp(0.75rem,4vw,4rem)] py-[clamp(1rem,3vw,2.5rem)] text-[clamp(1.75rem,5.6vw,5.25rem)] leading-[1.3] font-medium whitespace-nowrap text-(--word) underline-offset-[0.2em] [--ring:var(--word)] hover:underline focus-visible:-outline-offset-8"
          >
            {tasteName(taste)}
          </a>
        </li>
      ))}
    </ul>
    {newest.length > 0 && (
      <section
        aria-labelledby="newest-heading"
        className="px-[clamp(0.75rem,4vw,4rem)] py-[clamp(3rem,7vw,6rem)]"
      >
        <div className="mb-8 flex flex-wrap items-baseline justify-between gap-x-6">
          <h2 id="newest-heading" className="text-headline">
            มาใหม่
          </h2>
          <a
            href="/new-releases"
            className="inline-flex min-h-11 items-center underline underline-offset-4 hover:no-underline"
          >
            ดูสินค้ามาใหม่ทั้งหมด
          </a>
        </div>
        {/* The home page shows no prices. */}
        <ProductGrid products={newest} showOffer={false} className="grid-cols-2 lg:grid-cols-4" />
      </section>
    )}
  </main>
)
