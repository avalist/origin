import type { Block, CollectionConfig, Field, PayloadRequest } from 'payload'
import { checkContent } from './content-rules'
import { brandHeader } from './service-key'

/** The brand that the call names. Whoever holds the key can name any brand, so this only guards against mistakes. */
const brandOf = ({ headers, user }: PayloadRequest) => (user ? headers.get(brandHeader) : null)

/** The brand in the content, which `checkContent` has already checked. */
const brandIn = (data: unknown) => (data as { brandId?: string } | undefined)?.brandId

const text = (name: string): Field => ({ name, type: 'text' })
const ids = (name: string): Field => ({ name, type: 'text', hasMany: true })

/** Adds the version of the block's shape, so that a later change can tell them apart. */
const block = (slug: string, ...fields: Field[]): Block => ({
  slug,
  fields: [{ name: 'schemaVersion', type: 'number' }, ...fields],
})

/**
 * The content of each brand's storefront. References are plain IDs, because Payload would load a relationship in its
 * current state. `checkContent` holds the rules, since Payload alone drops or keeps unknown fields silently.
 */
export const storefrontContents: CollectionConfig = {
  slug: 'storefront-contents',
  access: {
    read: ({ req }) => {
      const brand = brandOf(req)
      return brand ? { brandId: { equals: brand } } : false
    },
    readVersions: ({ req }) => {
      const brand = brandOf(req)
      return brand ? { 'version.brandId': { equals: brand } } : false
    },
    create: ({ req, data }) => {
      const brand = brandOf(req)
      return Boolean(brand) && brandIn(data) === brand
    },
    update: ({ req, data }) => {
      const brand = brandOf(req)
      return brand && brandIn(data) === brand ? { brandId: { equals: brand } } : false
    },
    delete: () => false,
    admin: () => false,
  },
  hooks: {
    beforeOperation: [
      ({ args, operation }) =>
        // It also runs for reads, which carry no content.
        operation === 'create' || operation === 'update' || operation === 'updateByID'
          ? { ...args, data: checkContent(args.data) }
          : args,
    ],
  },
  lockDocuments: false,
  // 0 keeps every version. Autosave would rewrite one that is already recorded.
  versions: { maxPerDoc: 0, drafts: { autosave: false, schedulePublish: false } },
  fields: [
    { name: 'brandId', type: 'text', unique: true, index: true },
    text('saveId'),
    { name: 'schemaVersion', type: 'number' },
    { name: 'theme', type: 'group', fields: ['palette', 'logoImageId', 'bannerImageId'].map(text) },
    {
      name: 'blocks',
      type: 'blocks',
      blocks: [
        block('hero', text('heading'), text('text')),
        block('story', ...['heading', 'text', 'imageId', 'imageAlt'].map(text)),
        block('gallery', text('heading'), {
          name: 'images',
          type: 'array',
          fields: ['imageId', 'alt'].map(text),
        }),
        block('products', text('heading'), ids('productIds')),
        block('announcement', text('text')),
        block('contact', text('heading'), ids('channelIds')),
      ],
    },
  ],
}
