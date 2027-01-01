import { headerPart, Storefront, type StorefrontView } from '@origin/storefront-view'
import { ClosedChannelAlert } from '../../shared/ClosedChannelAlert'
import { channelNotice } from '../../shared/public-page'
import { SellerPanel } from '../../shared/SellerPanel'
import { shopImageUrl } from '../../shared/shop-image-url'
import type { Shop } from './load-shop'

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
        <div className="mx-auto max-w-[120rem] px-(--gut) py-4">
          <ClosedChannelAlert />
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
