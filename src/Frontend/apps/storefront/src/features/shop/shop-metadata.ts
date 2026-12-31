import type { Metadata } from 'next'
import { storefrontOrigin } from '../../shared/public-page'
import { shopImageUrl, type Shop } from './load-shop'

/** What search engines and link previews read about a shop. */
export function shopMetadata(shop: Shop): Metadata {
  const title = shop.seller.publicName
  const greeting = shop.blocks.find((block) => block.type === 'hero')
  const description =
    (greeting?.text ?? greeting?.heading)?.replace(/\s+/g, ' ').trim() ||
    `หน้าร้านของ ${title} ใน Coffee Collective`
  const cover = shop.theme.bannerImageId ?? shop.theme.logoImageId
  return {
    metadataBase: storefrontOrigin(),
    title,
    description,
    openGraph: {
      type: 'website',
      siteName: 'Coffee Collective',
      locale: 'th_TH',
      title,
      description,
      images: cover ? [shopImageUrl(shop, cover)] : [],
    },
  }
}
