import { headerPart, Storefront, type StorefrontView } from '@origin/storefront-view'
import { Alert } from '@origin/ui'
import { channelNotice } from '../../shared/public-page'
import { SellerPanel } from '../../shared/SellerPanel'
import { shopImageUrl, type Shop } from './load-shop'

/** @param isChannelClosed Whether the visitor comes back from a link out that is no longer allowed. */
export function ShopPage({ shop, isChannelClosed }: { shop: Shop; isChannelClosed: boolean }) {
  const covers = new Map(
    shop.blocks
      .flatMap((block) => block.products ?? [])
      .map((card) => [card.id, card.coverImageId]),
  )
  return (
    <div id="content" tabIndex={-1} className="outline-none">
      {isChannelClosed && (
        <div className="mx-auto max-w-[90rem] px-[clamp(1.25rem,5vw,5rem)] py-4">
          <Alert>
            <p className="font-semibold">ช่องทางนี้ใช้ไม่ได้ในตอนนี้</p>
            <p>ดูช่องทางอื่นของร้านในหน้านี้ หรือกลับมาใหม่ภายหลัง</p>
          </Alert>
        </div>
      )}
      <Storefront
        view={toView(shop)}
        imageUrl={(imageId) => shopImageUrl(shop, imageId)}
        coverUrl={(productId) =>
          `/api/v1/public/brands/${shop.brandId}/products/${productId}/images/${covers.get(productId)}`
        }
        channelNotice={channelNotice}
        // Inside a section, the shop's header does not count as a second header of the site.
        wrapPart={(partId, content) =>
          partId === headerPart ? (
            <section aria-label={shop.seller.publicName}>{content}</section>
          ) : (
            content
          )
        }
      >
        <SellerPanel seller={shop.seller} />
      </Storefront>
    </div>
  )
}

const toView = ({ slug, seller, theme, blocks }: Shop): StorefrontView => ({
  publicName: seller.publicName,
  theme,
  blocks: blocks.map((block) => ({
    ...block,
    products:
      block.products?.map(({ coverImageId, lowestPriceThb, pricesDiffer, ...card }) => ({
        ...card,
        hasCover: coverImageId !== null,
        href: `/${slug}/products/${card.id}`,
        price:
          lowestPriceThb === null ? null : { lowestThb: lowestPriceThb, differs: pricesDiffer },
      })) ?? null,
    channels:
      block.channels?.map(({ id, type, host }) => ({
        id,
        type,
        address: host,
        href: `/api/v1/public/shops/${slug}/channels/${id}/visit`,
      })) ?? null,
  })),
})
