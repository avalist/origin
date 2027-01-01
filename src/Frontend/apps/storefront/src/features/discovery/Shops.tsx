import { tasteName } from '@origin/storefront-view'
import { buttonVariants } from '@origin/ui'
import { coverUrl } from '../../shared/ProductGrid'
import type { loadHome } from './load-products'

const shown = 5

/** Who makes what stands above: one product beside a picture of the work, then a few shops by name, without a rank. */
export function Shops({
  shops,
  scenes,
  products,
}: Pick<Awaited<ReturnType<typeof loadHome>>, 'shops' | 'scenes' | 'products'>) {
  const featured = products.find(({ coverImageId }) => coverImageId !== null)
  return (
    <section aria-labelledby="shops-heading" className="px-(--pad)">
      <h2 id="shops-heading" className="text-headline">
        ทุกถุงมีคนทำ
      </h2>
      <div className="mt-[clamp(2rem,4vw,4rem)] grid grid-cols-[3fr_2fr] gap-(--inset) min-[60rem]:grid-cols-[2fr_1fr]">
        <img
          src="/home/hands.webp"
          alt="มือกำลังคัดเมล็ดในถาดพักของเครื่องคั่ว"
          loading="lazy"
          className={`h-[clamp(19rem,46vw,42rem)] w-full rounded-panel object-cover object-[50%_85%] ${featured ? '' : 'col-span-2'}`}
        />
        {featured && (
          <a
            href={`/${featured.slug}/products/${featured.id}`}
            data-taste={featured.primaryTaste}
            className="taste-plate group relative block overflow-clip rounded-panel text-(--word) [--ring:var(--color-espresso-ink)]"
          >
            <span className="absolute inset-x-[8%] top-[5%] text-center leading-[1.5]">
              <b className="line-clamp-2 text-[clamp(1.05rem,2vw,1.6rem)] leading-[1.4] font-semibold decoration-1 underline-offset-[0.3em] group-hover:underline">
                {featured.title}
              </b>
              <span className="block truncate">{featured.brandName}</span>
            </span>
            <img
              src={coverUrl(featured)}
              alt=""
              loading="lazy"
              className="standing absolute bottom-[9%] left-1/2 max-h-[66%] max-w-[76%] -translate-x-1/2"
            />
          </a>
        )}
      </div>
      <ul className="mt-[clamp(2.5rem,5vw,4.5rem)] divide-y border-y">
        {shops.slice(0, shown).map(({ slug, name, count }) => (
          <li
            key={slug}
            className="relative grid items-baseline gap-x-10 gap-y-1 py-5 md:grid-cols-[minmax(0,1fr)_22rem_8rem] md:py-7"
          >
            <h3 className="text-[1.3rem] leading-[1.4] font-semibold min-[60rem]:text-[1.75rem]">
              <a
                href={`/products?${new URLSearchParams({ brand: slug })}`}
                className="decoration-1 underline-offset-[0.25em] after:absolute after:inset-0 hover:underline"
              >
                {name}
              </a>
            </h3>
            <ul aria-label="รสที่มี" className="flex flex-wrap gap-x-4">
              {scenes
                .filter((scene) => scene.shops.includes(slug))
                .map(({ taste }) => (
                  <li key={taste} data-taste={taste} className="flex items-center gap-2">
                    <span aria-hidden="true" className="taste-dot" />
                    {tasteName(taste)}
                  </li>
                ))}
            </ul>
            <p className="text-muted-foreground md:text-right">
              {count.toLocaleString('en-US')} รายการ
            </p>
          </li>
        ))}
      </ul>
      {shops.length > shown && (
        <a href="/products" className={buttonVariants({ variant: 'quiet', className: 'mt-8' })}>
          ดูสินค้าจากทั้งหมด {shops.length.toLocaleString('en-US')} ร้าน
        </a>
      )}
    </section>
  )
}
