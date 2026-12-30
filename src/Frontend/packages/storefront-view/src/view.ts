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
}

export interface StorefrontChannel {
  id: string
  type: string
  address: string
  checkedAt: string
}
