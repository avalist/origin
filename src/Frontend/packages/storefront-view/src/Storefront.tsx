import { Fragment, type ReactNode } from 'react'
import { availabilityName, categoryName, channelTypeName, formatPrice, tasteName } from './labels'
import type { StorefrontBlock, StorefrontChannel, StorefrontProduct, StorefrontView } from './view'

/** Where the caller serves images from. */
interface ImageAddresses {
  imageUrl: (imageId: string) => string
  coverUrl: (productId: string) => string
}

/** The part with the logo, the banner and the brand's name. Every other part is a block and has the block's ID. */
export const headerPart = 'header'

interface StorefrontProps extends ImageAddresses {
  view: StorefrontView
  /**
   * Puts something of the caller around a part, such as a mark or a button. It is also called for a block that shows
   * nothing. Without it, the page has no extra elements.
   */
  wrapPart?: (partId: string, content: ReactNode) => ReactNode
  /** What a visitor must know before following a link to a channel. */
  channelNotice?: string
  /** Comes after the brand's own parts. */
  children?: ReactNode
}

/**
 * The page of one brand. It uses nothing that only a browser has, so a server can render it too. Text from the brand
 * is only ever rendered as text.
 */
export function Storefront({
  view,
  wrapPart = (_, content) => content,
  channelNotice,
  children,
  ...addresses
}: StorefrontProps) {
  const { publicName, theme, blocks } = view
  const { imageUrl } = addresses
  return (
    <div
      data-palette={theme.palette}
      className="mx-auto max-w-[90rem] space-y-[clamp(0.75rem,2vw,1.5rem)] p-[clamp(0.5rem,1.2vw,1rem)]"
    >
      {wrapPart(
        headerPart,
        <header className="grid overflow-clip rounded-panel bg-(--surface) text-(--on) md:has-[[data-banner]]:grid-cols-[1fr_52%]">
          {theme.bannerImageId && (
            <img
              data-banner
              src={imageUrl(theme.bannerImageId)}
              alt=""
              className="aspect-[3/2] size-full object-cover md:order-last"
            />
          )}
          <div className="flex flex-col justify-end gap-6 border-b-[1.5rem] border-(--floor) px-[clamp(1.25rem,5vw,5rem)] py-[clamp(2rem,6vw,5rem)]">
            {theme.logoImageId && (
              <img
                src={imageUrl(theme.logoImageId)}
                alt=""
                className="size-24 rounded-plate bg-page-ivory object-contain p-2 md:size-32"
              />
            )}
            <h1 className="text-[clamp(2.25rem,5.6vw,5.25rem)] leading-[1.3]">{publicName}</h1>
          </div>
        </header>,
      )}
      <main className="space-y-[clamp(0.75rem,2vw,1.5rem)]">
        {blocks.map((block) => (
          <Fragment key={block.id}>
            {wrapPart(
              block.id,
              <Block block={block} channelNotice={channelNotice} {...addresses} />,
            )}
          </Fragment>
        ))}
        {children}
      </main>
    </div>
  )
}

function Block({
  block: { type, heading, text, imageId, imageAlt, images, products, channels },
  imageUrl,
  coverUrl,
  channelNotice,
}: { block: StorefrontBlock } & ImageAddresses & Pick<StorefrontProps, 'channelNotice'>) {
  switch (type) {
    case 'hero':
      return (
        <section className="rounded-panel bg-(--floor) px-[clamp(1.25rem,5vw,5rem)] py-[clamp(2.5rem,8vw,7rem)] text-(--on)">
          {heading && <Heading>{heading}</Heading>}
          {text && <Text className="mt-5 text-(--on-soft)">{text}</Text>}
        </section>
      )
    case 'story':
      return (
        <section className="grid overflow-clip rounded-panel bg-(--surface) text-(--on) md:has-[img]:grid-cols-2">
          {imageId && (
            <img
              src={imageUrl(imageId)}
              alt={imageAlt ?? ''}
              loading="lazy"
              className="aspect-[4/3] size-full object-cover md:aspect-auto md:max-h-[44rem]"
            />
          )}
          <div className="px-[clamp(1.25rem,5vw,5rem)] py-[clamp(2.5rem,6vw,5rem)]">
            {heading && <Heading>{heading}</Heading>}
            {text && <Text className="mt-5">{text}</Text>}
          </div>
        </section>
      )
    case 'gallery':
      return (
        <PlainSection heading={heading ?? 'บรรยากาศของร้าน'}>
          <ul className="grid grid-cols-2 gap-[clamp(0.5rem,1.2vw,1rem)] md:grid-cols-3">
            {images?.map((image) => (
              <li key={image.imageId}>
                <img
                  src={imageUrl(image.imageId)}
                  alt={image.alt}
                  loading="lazy"
                  className="aspect-square size-full rounded-plate bg-(--surface) object-cover"
                />
              </li>
            ))}
          </ul>
        </PlainSection>
      )
    case 'products':
      // Without any product that qualifies, a heading alone would promise something that is not there.
      return products?.length ? (
        <PlainSection heading={heading ?? 'สินค้าของเรา'}>
          <ul className="grid grid-cols-2 gap-x-[clamp(0.75rem,1.6vw,1.5rem)] gap-y-8 md:grid-cols-3 lg:grid-cols-4">
            {products.map((product) => (
              <ProductCard key={product.id} product={product} coverUrl={coverUrl} />
            ))}
          </ul>
        </PlainSection>
      ) : null
    case 'announcement':
      return (
        <section className="rounded-panel bg-(--floor) px-[clamp(1.25rem,5vw,5rem)] py-6 text-(--on)">
          <Text className="font-medium">{text}</Text>
        </section>
      )
    case 'contact':
      return channels?.length ? (
        <section className="rounded-panel bg-(--surface) px-[clamp(1.25rem,5vw,5rem)] py-[clamp(2.5rem,6vw,5rem)] text-(--on)">
          <Heading>{heading ?? 'ช่องทางของร้าน'}</Heading>
          {channelNotice && <Text className="mt-5 text-(--on-soft)">{channelNotice}</Text>}
          <ul className="mt-8 grid gap-x-10 gap-y-6 md:grid-cols-2">
            {channels.map((channel) => (
              <Channel key={channel.id} channel={channel} />
            ))}
          </ul>
        </section>
      ) : null
    default:
      return null
  }
}

function PlainSection({ heading, children }: { heading: string; children: ReactNode }) {
  return (
    <section className="space-y-8 px-[clamp(1.25rem,5vw,5rem)] py-[clamp(2rem,5vw,4.5rem)]">
      <Heading>{heading}</Heading>
      {children}
    </section>
  )
}

const Heading = ({ children }: { children: ReactNode }) => (
  <h2 className="max-w-[24em] text-[clamp(1.75rem,4.2vw,3.5rem)] leading-[1.35] font-medium">
    {children}
  </h2>
)

/** Keeps the line breaks that the brand typed. */
const Text = ({ className, children }: { className: string; children: ReactNode }) => (
  <p className={`max-w-[36rem] whitespace-pre-line ${className}`}>{children}</p>
)

/** One product in a list. Where products of several brands stand together, it also names the brand. */
export function ProductCard({
  product: {
    id,
    title,
    category,
    primaryTaste,
    hasCover,
    href,
    availability,
    price,
    brandName,
    note,
  },
  coverUrl,
}: { product: StorefrontProduct } & Pick<ImageAddresses, 'coverUrl'>) {
  const offer = price
    ? `${price.differs ? 'เริ่มต้น ' : ''}${formatPrice(price.lowestThb)}`
    : availability && availabilityName(availability)
  return (
    <li className={href ? 'relative min-w-0' : 'min-w-0'}>
      <div
        data-taste={primaryTaste}
        className="taste-plate grid aspect-[4/5] place-items-center overflow-clip rounded-plate p-[10%]"
      >
        {/* The title below says what this is. */}
        {hasCover && (
          <img
            src={coverUrl(id)}
            alt=""
            loading="lazy"
            className="size-full min-h-0 rounded-thumb object-contain"
          />
        )}
      </div>
      <h3 className="mt-3 text-[1.0625rem] leading-[1.4] font-semibold md:text-title">
        {href ? (
          // The whole card can be pressed, and only the title names the link.
          <a href={href} className="after:absolute after:inset-0 hover:underline">
            {title}
          </a>
        ) : (
          title
        )}
      </h3>
      {brandName && <p className="font-medium">{brandName}</p>}
      <p className="text-soft-ink">
        {[tasteName(primaryTaste), categoryName(category)].filter(Boolean).join(' · ')}
      </p>
      {offer && <p className="mt-1 font-medium">{offer}</p>}
      {note && <p className="mt-1 text-soft-ink">{note}</p>}
    </li>
  )
}

/** Without `href` the address is text only. */
const Channel = ({ channel: { type, address, href } }: { channel: StorefrontChannel }) => (
  <li className="min-w-0">
    {href ? (
      <a
        href={href}
        target="_blank"
        rel="noopener nofollow"
        className="flex min-h-12 items-center justify-between gap-4 rounded-pill border border-current px-6 py-2 [--ring:var(--on)] hover:bg-(--floor)"
      >
        <span className="min-w-0 wrap-anywhere">
          <span className="font-semibold">{channelTypeName(type)}</span> {address}
          <span className="sr-only"> (เปิดแท็บใหม่)</span>
        </span>
        <span aria-hidden="true">↗</span>
      </a>
    ) : (
      <>
        <p className="font-semibold">{channelTypeName(type)}</p>
        <p className="break-words">{address}</p>
      </>
    )}
  </li>
)
