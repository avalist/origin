import type { Metadata } from 'next'
import { pageMetadata } from '../../shared/public-page'
import { shopImageUrl } from '../../shared/shop-image-url'
import type { Shop } from './load-shop'

/** What search engines and link previews read about a shop. */
export function shopMetadata(shop: Shop): Metadata {
  const title = shop.seller.publicName
  const greeting = shop.blocks.find((block) => block.type === 'hero')
  const cover = shop.theme.bannerImageId ?? shop.theme.logoImageId
  return pageMetadata({
    title,
    description:
      (greeting?.text ?? greeting?.heading)?.trim() || `หน้าร้านของ ${title} ใน Coffee Collective`,
    imageUrl: cover ? shopImageUrl(shop, cover) : undefined,
  })
}
