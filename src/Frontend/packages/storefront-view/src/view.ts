/** A storefront with its products and channels already resolved. The API's preview answer has this shape. */
export interface StorefrontView {
  publicName: string
  theme: { palette: string; logoImageId?: string | null; bannerImageId?: string | null }
  blocks: readonly StorefrontBlock[]
}

/** Fields that a type does not have are null. A type that is not known here is left out of the page. */
export interface StorefrontBlock {
  id: string
  type: string
  heading: string | null
  text: string | null
  imageId: string | null
  imageAlt: string | null
  images: readonly { imageId: string; alt: string }[] | null
  products: readonly StorefrontProduct[] | null
  channels: readonly StorefrontChannel[] | null
}

export interface StorefrontProduct {
  id: string
  title: string
  category: string
  primaryTaste: string
  hasCover: boolean
  /** The page of the product. Without it, the card is not a link. */
  href?: string
  /** The code. The card says it in words if there is no price. */
  availability?: string
  /** The lowest price of an available size, and whether another one costs more. */
  price?: { lowestThb: string; differs: boolean } | null
  /** Who sells it, where products of several brands stand together. */
  brandName?: string
  /** One more line, such as when it was first published. */
  note?: string
}

export interface StorefrontChannel {
  id: string
  type: string
  /** What the visitor reads about where the channel is: its address, or only the host. */
  address: string
  /** Leads to the channel, in a new tab. Show `channelNotice` with it. */
  href?: string
}
