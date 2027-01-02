import type { components } from '@origin/api-client'
import { ProductCard } from '@origin/storefront-view'
import type { ReactNode } from 'react'
import { formatDay } from './day'

type Card = components['schemas']['DiscoveredProductCard']

/** Only for a product that has a cover. */
export const coverUrl = ({
  brandId,
  id,
  coverImageId,
}: Pick<Card, 'brandId' | 'id' | 'coverImageId'>) =>
  `/api/v1/public/brands/${brandId}/products/${id}/images/${coverImageId}`

/** The distances in a grid of cards. The columns come from the caller. */
export const productGrid =
  'grid gap-x-[clamp(0.9rem,2vw,1.75rem)] gap-y-[clamp(2.75rem,5vw,4.5rem)]'

interface CardOptions {
  /** Off where the brand already stands beside the card. */
  showBrand?: boolean
  /** The price, or why there is none. */
  showOffer?: boolean
  /** When the product was first published. */
  showDate?: boolean
}

/** Products of several brands, so each card names its brand. */
export function ProductGrid({
  products,
  className,
  ...options
}: {
  products: readonly Card[]
  /** The columns. */
  className: string
} & CardOptions) {
  return (
    <ul className={`${productGrid} ${className}`}>
      {products.map((card) => (
        <DiscoveredCard key={card.id} card={card} {...options} />
      ))}
    </ul>
  )
}

/** @param children Something else to press, below the card. */
export const DiscoveredCard = ({
  card,
  showBrand = true,
  showOffer = true,
  showDate = false,
  children,
}: { card: Card; children?: ReactNode } & CardOptions) => (
  <ProductCard
    product={{
      id: card.id,
      title: card.title,
      category: card.category,
      primaryTaste: card.primaryTaste,
      hasCover: card.coverImageId !== null,
      href: `/${card.slug}/products/${card.id}`,
      brandName: showBrand ? card.brandName : undefined,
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
  >
    {children}
  </ProductCard>
)
