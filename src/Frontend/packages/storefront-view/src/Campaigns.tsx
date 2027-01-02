import { buttonVariants } from '@origin/ui'
import type { CSSProperties } from 'react'
import { categoryName, tasteName } from './labels'

/** A product in a place that a brand pays for. */
export interface CampaignProduct {
  id: string
  title: string
  category: string
  taste: string
  notes?: string | null
  /** The page of the product. */
  href: string
  /** The address of its cover. */
  cover: string
  brandName: string
}

/** Stands on every place that a brand pays for. It takes the colour of the text around it. */
export const Sponsored = ({ className = '' }: { className?: string }) => (
  <span
    className={`inline-block rounded-pill border border-current px-3 text-[0.9375rem] leading-[1.75] font-normal whitespace-nowrap ${className}`}
  >
    {/* Where the word breaks in a place that is narrower than it, such as one day on a phone. */}
    สปอน
    <wbr />
    เซอร์
  </span>
)

/** A pack that stands on a floor. The place sets `--pack`, the height of a full bag. The name stands beside it. */
export const Pack = ({
  src,
  scale = 1,
  isEager = false,
}: {
  src: string
  /** The height beside a full coffee bag. Covers of products have the empty space above a smaller pack in the image. */
  scale?: number
  isEager?: boolean
}) => (
  <img
    src={src}
    alt=""
    loading={isEager ? 'eager' : 'lazy'}
    className="pack standing"
    style={{ '--scale': scale } as CSSProperties}
  />
)

/** One launch. `fitCovers` finds the cover and says how it stands. */
export const LaunchScene = ({
  product: { title, category, taste, href, cover, brandName },
  isSponsored = false,
}: {
  product: CampaignProduct
  /** Whether the brand pays for it. Then it must have the label. */
  isSponsored?: boolean
}) => (
  <div data-taste={taste} className="taste-plate launch-scene">
    <img
      src={cover}
      alt=""
      data-cover=""
      suppressHydrationWarning
      className="standing launch-cover"
    />
    <div className="launch-facts">
      <h2>{title}</h2>
      <p>{brandName}</p>
      <p>{[tasteName(taste), categoryName(category)].filter(Boolean).join(' · ')}</p>
      <a href={href} className={buttonVariants({ className: 'launch-link' })}>
        ดูสินค้า<span className="sr-only"> {title}</span>
      </a>
      {/* Not beside the brand, where a long name would cut it off. */}
      {isSponsored && <Sponsored className="ml-3" />}
    </div>
  </div>
)

/** One paid product for people who look at its taste. */
export const FeaturedPlate = ({
  product: { title, category, taste, notes, href, cover, brandName },
}: {
  product: CampaignProduct
}) => (
  <div data-taste={taste} className="taste-plate featured">
    <div className="featured-pack">
      <Pack src={cover} />
    </div>
    <div className="featured-text">
      <p>
        รส{tasteName(taste)}เหมือนกัน แต่เป็น{categoryName(category)} <Sponsored className="ml-1" />
      </p>
      <h3>
        <a href={href}>{title}</a>
      </h3>
      <p>{[brandName, notes].filter(Boolean).join(' · ')}</p>
    </div>
  </div>
)

/** One brand: its name in the corner of a picture of its work, and its products on the seam below. Absent without products. */
export function Spotlight({
  brand,
  image,
  text,
  products,
}: {
  brand: {
    name: string
    province: string
    /** Null while the brand has no page. */
    href: string | null
  }
  image: { src: string; alt: string }
  text: string
  products: readonly CampaignProduct[]
}) {
  const [first] = products
  if (!first) return null
  return (
    <section aria-labelledby="spotlight-heading" className="spotlight">
      <img src={image.src} alt={image.alt} loading="lazy" className="spotlight-photo" />
      <div className="spotlight-name">
        <h2 id="spotlight-heading">{brand.name}</h2>
        <p>
          แบรนด์{categoryName(first.category)}จาก{brand.province} <Sponsored className="ml-1" />
        </p>
      </div>
      <div className="spotlight-floor">
        <div className="max-w-[30rem]">
          <p className="text-[1.25rem] leading-[1.65]">{text}</p>
          {brand.href && (
            <a
              href={brand.href}
              className={buttonVariants({ variant: 'quiet', className: 'mt-6' })}
            >
              ไปหน้าร้าน{brand.name}
            </a>
          )}
        </div>
        <ul>
          {products.map(({ id, title, category, notes, href, cover }) => (
            <li key={id} className="relative">
              <Pack src={cover} />
              <h3 className="mt-4 text-title">
                <a href={href} className="stretched">
                  {title}
                </a>
              </h3>
              <p>{[categoryName(category), notes].filter(Boolean).join(' · ')}</p>
            </li>
          ))}
        </ul>
      </div>
    </section>
  )
}

/**
 * Products of several brands for one occasion, until the day it ends. Up to five stand in one row, and more in two. Up
 * to three leave room for the words beside them. Absent without products.
 */
export function SeasonalCollection({
  name,
  text,
  lastDay,
  products,
}: {
  name: string
  text: string
  /** Already written out for people. */
  lastDay: string
  products: readonly CampaignProduct[]
}) {
  const count = products.length
  if (count === 0) return null
  return (
    <section
      aria-labelledby="season-heading"
      className="season"
      data-few={count <= 3 ? count : undefined}
      style={{ '--columns': count <= 5 ? count : Math.ceil(count / 2) } as CSSProperties}
    >
      <div className="season-title">
        <h2 id="season-heading">{name}</h2>
        <div>
          <p className="max-w-[28rem]">{text}</p>
          <p className="mt-3">
            ถึง {lastDay} <Sponsored className="ml-1" />
          </p>
        </div>
      </div>
      <ul>
        {products.map(({ id, title, category, href, cover, brandName }) => (
          <li key={id}>
            <div className="season-stand">
              <Pack src={cover} />
            </div>
            <h3>
              <a href={href} className="stretched">
                {title}
              </a>
            </h3>
            <p>{brandName}</p>
            <p>{categoryName(category)}</p>
          </li>
        ))}
      </ul>
    </section>
  )
}

/** What a brand asks for, before visitors can see it. */
export interface CampaignView {
  type: string
  /** In their order. Without any, the place stays empty. */
  products: readonly Omit<CampaignProduct, 'href'>[]
  /** What only a Brand Spotlight has. */
  spotlight?: {
    brand: { name: string; province: string }
    image: { src: string; alt: string }
    text: string
  }
  /** What only a Seasonal Collection has. */
  season?: { name: string; text: string; lastDay: string }
}

/** One campaign as the home page will show it. Its links lead nowhere yet, so nothing in it can be pressed. */
export function CampaignPreview({ type, products, spotlight, season }: CampaignView) {
  const shown = products.map((product) => ({ ...product, href: '#' }))
  const [first] = shown
  if (!first) return null
  return (
    <div inert className="campaign-preview">
      {spotlight ? (
        <Spotlight {...spotlight} brand={{ ...spotlight.brand, href: '#' }} products={shown} />
      ) : season ? (
        <SeasonalCollection {...season} products={shown} />
      ) : type === 'product_launch' ? (
        <LaunchScene product={first} isSponsored />
      ) : (
        <FeaturedPlate product={first} />
      )}
    </div>
  )
}
