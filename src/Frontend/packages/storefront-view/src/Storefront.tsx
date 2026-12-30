import { Fragment, type ReactNode } from 'react'
import { categoryName, channelTypeName, formatDay, tasteName } from './labels'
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
}

/**
 * The page of one brand. It uses nothing that only a browser has, so a server can render it too. Text from the brand
 * is only ever rendered as text.
 */
export function Storefront({
  view,
  wrapPart = (_, content) => content,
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
            {wrapPart(block.id, <Block block={block} {...addresses} />)}
          </Fragment>
        ))}
      </main>
    </div>
  )
}

function Block({
  block: { type, heading, text, imageId, imageAlt, images, products, channels },
  imageUrl,
  coverUrl,
}: { block: StorefrontBlock } & ImageAddresses) {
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
              <Product key={product.id} product={product} coverUrl={coverUrl} />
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

function Product({
  product: { id, title, category, primaryTaste, hasCover },
  coverUrl,
}: { product: StorefrontProduct } & Pick<ImageAddresses, 'coverUrl'>) {
  return (
    <li className="min-w-0">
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
      <h3 className="mt-3 text-[1.0625rem] leading-[1.4] font-semibold md:text-title">{title}</h3>
      <p className="text-soft-ink">
        {[tasteName(primaryTaste), categoryName(category)].filter(Boolean).join(' · ')}
      </p>
    </li>
  )
}

/** The address is not a link yet. A link out needs a notice that the purchase happens elsewhere. */
const Channel = ({ channel: { type, address, checkedAt } }: { channel: StorefrontChannel }) => (
  <li className="min-w-0">
    <p className="font-semibold">{channelTypeName(type)}</p>
    <p className="break-words">{address}</p>
    <p className="text-[0.9375rem] text-(--on-soft)">ตรวจช่องทางเมื่อ {formatDay(checkedAt)}</p>
  </li>
)
