import { categoryName } from '@origin/storefront-view'
import { buttonVariants } from '@origin/ui'
import { coverUrl } from '../../shared/ProductGrid'
import type { HomeShop } from './load-products'

/**
 * Who makes what stands above: a few shops, without a rank. Each tells what it sells, where it is, what it says itself
 * and how its products look, as far as it is known. A name leads to the shop, if it has a page.
 */
export function Shops({
  shops,
  shopTotal,
}: {
  shops: readonly HomeShop[]
  /** How many brands have products now. */
  shopTotal: number
}) {
  return (
    <section aria-labelledby="shops-heading" className="px-(--pad)">
      <h2 id="shops-heading" className="text-headline">
        ทุกชิ้นมีคนทำ
      </h2>
      <ul className="mt-[clamp(1.5rem,3vw,2.5rem)] divide-y border-y">
        {shops.map((shop) => (
          <ShopRow key={shop.slug} shop={shop} />
        ))}
      </ul>
      {shopTotal > shops.length && (
        <a href="/brands" className={buttonVariants({ variant: 'quiet', className: 'mt-8' })}>
          ดูทั้งหมด {shopTotal.toLocaleString('en-US')} แบรนด์
        </a>
      )}
    </section>
  )
}

/** One brand in a list, here and on the page of all brands. */
export const ShopRow = ({
  shop: { slug, name, categories, province, opening, products, hasPage },
}: {
  shop: HomeShop
}) => {
  const sells = list.format(categories.flatMap((code) => categoryName(code) ?? []))
  return (
    <li className="relative flex items-center justify-between gap-x-5 py-4 md:gap-x-10 md:py-5">
      <div className="min-w-0 grow items-baseline gap-x-10 lg:grid lg:grid-cols-[minmax(0,5fr)_minmax(0,6fr)]">
        <div>
          <h3 className="text-[1.3rem] leading-[1.4] font-semibold wrap-anywhere min-[60rem]:text-[1.75rem]">
            <a
              href={hasPage ? `/${slug}` : `/products?${new URLSearchParams({ brand: slug })}`}
              className="decoration-1 underline-offset-[0.25em] after:absolute after:inset-0 hover:underline"
            >
              {name}
            </a>
          </h3>
          <p>{[sells, province && `จาก${province}`].filter(Boolean).join(' ')}</p>
        </div>
        {opening && (
          <p className="mt-1 line-clamp-2 max-w-[30rem] text-balance text-muted-foreground lg:mt-0">
            {opening}
          </p>
        )}
      </div>
      {/* The name already leads to the shop, and its page names the products. Small screens have room for one.
      On others the list is as wide as three, so that the rows line up. */}
      <ul aria-hidden="true" className="flex shrink-0 gap-x-3 md:w-[16.5rem]">
        {products.map((product) => (
          <li
            key={product.id}
            data-taste={product.primaryTaste}
            className="taste-plate relative aspect-[4/5] w-20 overflow-clip rounded-thumb max-md:not-first:hidden"
          >
            <img
              src={coverUrl(product)}
              alt=""
              loading="lazy"
              data-cover=""
              suppressHydrationWarning
              className="standing card-cover"
            />
          </li>
        ))}
      </ul>
    </li>
  )
}

const list = new Intl.ListFormat('th')
