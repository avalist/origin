import { availabilityName, categoryName, formatPrice } from '@origin/storefront-view'
import { attributeName } from '../../shared/attribute-name'
import { ClosedChannelAlert } from '../../shared/ClosedChannelAlert'
import { ProductGrid } from '../../shared/ProductGrid'
import { SellerPanel } from '../../shared/SellerPanel'
import type { SavedState } from '../../shared/load-saved-state'
import { FavoriteButton, FollowButton, SaveProblem } from '../../shared/SaveForms'
import { BuyPanel } from './BuyPanel'
import { productImageUrl, type ProductAnswer, type RelatedProducts } from './load-product'

/**
 * @param related Without any, the section is absent.
 * @param saved Without it, the buttons to save and follow are absent.
 * @param isChannelClosed Whether the visitor comes back from a link out that is no longer allowed.
 */
export function ProductPage({
  answer,
  related,
  saved,
  problem,
  isChannelClosed,
}: {
  answer: ProductAnswer
  related: RelatedProducts
  saved?: SavedState
  problem: unknown
  isChannelClosed: boolean
}) {
  const { product, seller, sizes } = answer
  const path = `/${answer.slug}/products/${product.id}`
  const otherImageIds = product.imageIds.filter((id) => id !== product.coverImageId)
  return (
    <main
      id="content"
      tabIndex={-1}
      className="mx-auto max-w-[120rem] space-y-[clamp(4rem,9vw,8rem)] px-(--inset) pb-[clamp(3.5rem,8vw,7.5rem)] outline-none"
    >
      <article className="grid items-start min-[60rem]:grid-cols-[1.05fr_1fr]">
        <Stage answer={answer} />
        <div className="min-w-0 space-y-7 px-(--pad) pt-[clamp(1.75rem,3vw,2.5rem)] min-[60rem]:pl-[clamp(2rem,5vw,5rem)]">
          {isChannelClosed && <ClosedChannelAlert />}
          <SaveProblem problem={problem} />
          <header className="space-y-3">
            <h1 className="text-[clamp(2.2rem,4.2vw,3.6rem)]">{product.title}</h1>
            <div className="flex flex-wrap items-center gap-x-5 gap-y-2">
              <p>
                ขายโดย{' '}
                {answer.storefrontShown ? (
                  <a
                    href={`/${answer.slug}`}
                    className="inline-flex min-h-11 items-center font-medium underline underline-offset-4 hover:no-underline"
                  >
                    {seller.publicName}
                  </a>
                ) : (
                  <span className="font-medium">{seller.publicName}</span>
                )}{' '}
                {seller.province}
              </p>
              {saved && <FollowButton saved={saved} brandId={answer.brandId} returnTo={path} />}
            </div>
            <Words
              words={[product.primaryTasteLabel, ...product.otherTastes, ...product.tags]}
              className="text-[1.25rem] leading-[1.6] min-[60rem]:text-[1.5rem]"
            />
            {saved && (
              <FavoriteButton
                saved={saved}
                productId={product.id}
                returnTo={path}
                canSave={sizes.some(({ availability }) => availability !== 'discontinued')}
              />
            )}
          </header>
          <p className="max-w-[36rem] whitespace-pre-line">{product.description}</p>
          <Sizes sizes={sizes} />
          <BuyPanel answer={answer} />
          <Facts answer={answer} />
        </div>
      </article>
      {otherImageIds.length > 0 && (
        <section aria-label="ภาพอื่นของสินค้า">
          <ul className="grid grid-cols-2 gap-(--inset) md:grid-cols-3">
            {otherImageIds.map((imageId, index) => (
              <li key={imageId}>
                <img
                  src={productImageUrl(answer, imageId)}
                  alt={`${product.title} ภาพที่ ${index + 2}`}
                  loading="lazy"
                  className="aspect-square size-full rounded-plate bg-card object-contain"
                />
              </li>
            ))}
          </ul>
        </section>
      )}
      <SellerPanel seller={seller} />
      {related.length > 0 && (
        <section aria-labelledby="related-heading" className="px-(--pad)">
          <h2 id="related-heading" className="mb-8 text-headline">
            รสใกล้เคียงกัน
          </h2>
          <ProductGrid products={related} className="grid-cols-2 lg:grid-cols-4" />
        </section>
      )}
    </main>
  )
}

/** The cover in front of the colours of its main taste. It stays in view while the facts beside it scroll. */
const Stage = ({ answer }: { answer: ProductAnswer }) => (
  <div
    data-taste={answer.product.primaryTaste}
    className="taste-plate stage relative flex h-[26rem] overflow-clip flex-col gap-4 rounded-panel px-(--pad) pt-4 pb-10 min-[60rem]:sticky min-[60rem]:top-(--inset) min-[60rem]:h-[calc(100dvh-4.75rem-var(--inset))] min-[60rem]:max-h-[56rem] min-[60rem]:min-h-[30rem] min-[60rem]:pt-6 min-[60rem]:pb-20"
  >
    <p className="relative z-1 text-[1.75rem] leading-[1.4] font-medium text-(--word) min-[60rem]:text-[clamp(2.5rem,4vw,3.75rem)]">
      {answer.product.primaryTasteLabel}
    </p>
    <div className="flex min-h-0 grow items-end justify-center">
      <img
        src={productImageUrl(answer, answer.product.coverImageId)}
        alt={answer.product.title}
        fetchPriority="high"
        data-cover=""
        suppressHydrationWarning
        className="standing stage-cover"
      />
    </div>
  </div>
)

/** Words that never break inside. */
const Words = ({ words, className }: { words: string[]; className: string }) => (
  <ul className={`flex flex-wrap gap-x-[0.9em] ${className}`}>
    {words.map((word) => (
      <li key={word}>{word}</li>
    ))}
  </ul>
)

/** Every size as it is now. Nothing is chosen here, because nothing is ordered here. */
const Sizes = ({ sizes }: Pick<ProductAnswer, 'sizes'>) => (
  <table className="w-full text-left">
    <caption className="pb-2 text-left font-semibold">ขนาดและราคา</caption>
    <thead className="sr-only">
      <tr>
        <th scope="col">ขนาด</th>
        <th scope="col">ราคา</th>
        <th scope="col">สถานะขาย</th>
      </tr>
    </thead>
    <tbody className="divide-y border-y">
      {sizes.map(({ id, grams, format, grind, priceThb, availability }) => (
        <tr key={id} className="align-baseline">
          <th scope="row" className="py-3 pr-4 font-normal">
            <span className="font-medium">{grams.toLocaleString('en-US')} กรัม</span>{' '}
            <span className="text-muted-foreground">
              {[format, grind].filter(Boolean).join(' · ')}
            </span>
          </th>
          <td className="py-3 pr-4 font-medium whitespace-nowrap">{formatPrice(priceThb)}</td>
          <td className="py-3 text-right">{availabilityName(availability)}</td>
        </tr>
      ))}
    </tbody>
  </table>
)

type Fact = [name: string | undefined, value: string | null | undefined]

/** The rest of what the brand wrote. What the brand claims is named as its own words. */
function Facts({ answer: { product } }: { answer: ProductAnswer }) {
  const facts: Fact[] = [
    ['หมวดสินค้า', categoryName(product.category)],
    ...product.attributes.map(({ field, label }): Fact => [attributeName(field), label]),
    ['โกโก้', product.cacaoPercentage === null ? null : `${product.cacaoPercentage}%`],
    ['คำบอกรสเพิ่มเติม', product.notes],
    ['คำกล่าวอ้างของร้าน', product.claims],
  ]
  return (
    <dl className="grid grid-cols-2 gap-x-5 gap-y-4 border-b pb-5">
      {facts
        .filter(([name, value]) => name && value)
        .map(([name, value]) => (
          <div
            key={name}
            className={value === product.notes || value === product.claims ? 'col-span-2' : ''}
          >
            <dt className="text-muted-foreground">{name}</dt>
            <dd className="whitespace-pre-line">{value}</dd>
          </div>
        ))}
    </dl>
  )
}
