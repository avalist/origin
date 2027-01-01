import { availabilityName, channelTypeName } from '@origin/storefront-view'
import { buttonVariants } from '@origin/ui'
import { channelNotice } from '../../shared/public-page'
import type { ProductAnswer } from './load-product'

/** The links to buy, or why there are none. The API sends channels only while a size is available. */
export function BuyPanel({
  answer: { slug, seller, storefrontShown, product, sizes, channels },
}: {
  answer: ProductAnswer
}) {
  if (channels.length === 0) {
    const isAvailable = sizes.some(({ availability }) => availability === 'available')
    return (
      <div className="space-y-4">
        <p className="font-semibold">
          {isAvailable ? 'ร้านยังไม่มีช่องทางที่เปิดให้ซื้อ' : availabilityName(stateOf(sizes))}
        </p>
        {storefrontShown && (
          <a href={`/${slug}`} className={buttonVariants({ variant: 'quiet' })}>
            ดูสินค้าอื่นของ{seller.publicName}
          </a>
        )}
      </div>
    )
  }
  return (
    <section aria-labelledby="buy-heading" className="space-y-4">
      <h2 id="buy-heading">ซื้อที่ช่องทางของร้าน</h2>
      <p className="max-w-[36rem] text-muted-foreground">{channelNotice}</p>
      <ul className="flex flex-wrap gap-3">
        {channels.map(({ id, type, host }) => (
          <li key={id} className="max-w-full">
            <a
              href={`/api/v1/public/shops/${slug}/products/${product.id}/channels/${id}/visit`}
              target="_blank"
              rel="noopener nofollow"
              className={buttonVariants({ className: 'max-w-full' })}
            >
              <span className="min-w-0 wrap-anywhere">
                <span className="font-semibold">{channelTypeName(type)}</span> {host}
                <span className="sr-only"> (เปิดแท็บใหม่)</span>
              </span>
              <span aria-hidden="true">↗</span>
            </a>
          </li>
        ))}
      </ul>
    </section>
  )
}

/** The state of a product without an available size, in the same order as on its card. */
const stateOf = (sizes: ProductAnswer['sizes']) =>
  ['coming_soon', 'sold_out'].find((state) =>
    sizes.some(({ availability }) => availability === state),
  ) ?? 'discontinued'
