import type { components } from '@origin/api-client'
import { ProductCard } from '@origin/storefront-view'
import { formatDay } from './day'

type Card = components['schemas']['DiscoveredProductCard']

/** Only for a product that has a cover. */
export const coverUrl = ({
  brandId,
  id,
  coverImageId,
}: Pick<Card, 'brandId' | 'id' | 'coverImageId'>) =>
  `/api/v1/public/brands/${brandId}/products/${id}/images/${coverImageId}`

/** Products of several brands, so each card names its brand. */
export function ProductGrid({
  products,
  className,
  showOffer = true,
  showDate = false,
}: {
  products: readonly Card[]
  /** The columns. */
  className: string
  /** The price, or why there is none. */
  showOffer?: boolean
  /** When the product was first published. */
  showDate?: boolean
}) {
  return (
    <ul
      className={`grid gap-x-[clamp(0.9rem,2vw,1.75rem)] gap-y-[clamp(2.75rem,5vw,4.5rem)] ${className}`}
    >
      {products.map((card) => (
        <ProductCard
          key={card.id}
          product={{
            id: card.id,
            title: card.title,
            category: card.category,
            primaryTaste: card.primaryTaste,
            hasCover: card.coverImageId !== null,
            href: `/${card.slug}/products/${card.id}`,
            brandName: card.brandName,
            note:
              showDate && card.firstPublishedAt
                ? `เผยแพร่ครั้งแรก ${formatDay(card.firstPublishedAt)}`
                : undefined,
            ...(showOffer && {
              availability: card.availability,
              price:
                card.lowestPriceThb === null
                  ? null
                  : { lowestThb: card.lowestPriceThb, differs: card.pricesDiffer },
            }),
          }}
          coverUrl={() => coverUrl(card)}
        />
      ))}
    </ul>
  )
}
