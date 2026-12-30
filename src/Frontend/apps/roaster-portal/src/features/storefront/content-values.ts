import { z } from 'zod'
import { textProblems } from './labels'
import type { Content } from './queries'

export const blockTypes = [
  'hero',
  'story',
  'gallery',
  'products',
  'announcement',
  'contact',
] as const
export type BlockType = (typeof blockTypes)[number]

export const maxBlocks = 12
const singleTypes: readonly string[] = ['hero', 'contact'] satisfies BlockType[]
export const listLimits = {
  images: { min: 2, max: 8 },
  productIds: { min: 1, max: 12 },
  channelIds: { min: 1, max: 8 },
}
const schemaVersion = 1

const text = z.string().trim()
const fields = z.object({
  palette: z.string(),
  logoImageId: z.string(),
  bannerImageId: z.string(),
  blocks: z.array(
    // Every type has all the fields, and those that it does not use stay empty.
    z.object({
      id: z.string(),
      type: z.string(),
      heading: text,
      text,
      imageId: z.string(),
      imageAlt: text,
      images: z.array(z.object({ imageId: z.string(), alt: text })),
      productIds: z.array(z.string()),
      channelIds: z.array(z.string()),
    }),
  ),
})

/** What the form holds. A text or a choice that is not made is empty. */
export type StorefrontValues = z.infer<typeof fields>
export type BlockValues = StorefrontValues['blocks'][number]

const headingLength = 80
const altLength = 150

/** Mirrors the server's rules, which decide. */
export const storefrontSchema = fields.superRefine(({ blocks }, context) => {
  blocks.forEach((block, index) => {
    const report = (path: (string | number)[], message?: string) => {
      if (message) context.addIssue({ code: 'custom', path: ['blocks', index, ...path], message })
    }
    const checkText = (
      name: 'heading' | 'text' | 'imageAlt',
      max: number,
      rules: { isRequired?: boolean; hasLines?: boolean } = {},
    ) => report([name], textProblem(block[name], max, rules))
    const checkCount = (name: keyof typeof listLimits) => {
      const { min, max } = listLimits[name]
      const count = block[name].length
      if (count < min || count > max)
        report([name], min === 1 ? `เลือกอย่างน้อย 1 รายการ` : `เลือก ${min} ถึง ${max} รายการ`)
    }

    switch (block.type) {
      case 'hero':
        checkText('heading', headingLength, { isRequired: true })
        checkText('text', 300, { hasLines: true })
        break
      case 'story':
        checkText('heading', headingLength, { isRequired: true })
        checkText('text', 3000, { isRequired: true, hasLines: true })
        if (block.imageId) checkText('imageAlt', altLength, { isRequired: true })
        break
      case 'gallery':
        checkText('heading', headingLength)
        checkCount('images')
        block.images.forEach(({ alt }, position) =>
          report(['images', position, 'alt'], textProblem(alt, altLength, { isRequired: true })),
        )
        break
      case 'products':
        checkText('heading', headingLength)
        checkCount('productIds')
        break
      case 'announcement':
        checkText('text', 200, { isRequired: true, hasLines: true })
        break
      case 'contact':
        checkText('heading', headingLength)
        checkCount('channelIds')
        break
    }
  })
})

function textProblem(
  value: string,
  max: number,
  { isRequired, hasLines }: { isRequired?: boolean; hasLines?: boolean },
) {
  if (!value) return isRequired ? textProblems.required : undefined
  if (value.length > max) return textProblems.tooLong(max)
  const line = hasLines ? value.replaceAll('\n', '') : value
  return /<[a-z/!?]|[\p{Cc}\u2028\u2029]/iu.test(line) ? textProblems.markup : undefined
}

export const newBlock = (type: BlockType): BlockValues => ({
  id: crypto.randomUUID(),
  type,
  heading: '',
  text: '',
  imageId: '',
  imageAlt: '',
  images: [],
  productIds: [],
  channelIds: [],
})

export const isEmptyBlock = (block: BlockValues) =>
  !block.heading.trim() &&
  !block.text.trim() &&
  !block.imageId &&
  block.images.length + block.productIds.length + block.channelIds.length === 0

/** The types that the page still has room for. */
export const typesThatFit = (blocks: readonly BlockValues[]) =>
  blocks.length >= maxBlocks
    ? []
    : blockTypes.filter(
        (type) => !singleTypes.includes(type) || !blocks.some((block) => block.type === type),
      )

/** Where the page uses an image. */
export const usesImage = (
  { logoImageId, bannerImageId, blocks }: StorefrontValues,
  imageId: string,
) =>
  logoImageId === imageId ||
  bannerImageId === imageId ||
  blocks.some(
    (block) => block.imageId === imageId || block.images.some((image) => image.imageId === imageId),
  )

export const toValues = ({ theme, blocks }: Content): StorefrontValues => ({
  palette: theme.palette,
  logoImageId: theme.logoImageId ?? '',
  bannerImageId: theme.bannerImageId ?? '',
  blocks: blocks.map((block) => ({
    id: block.id,
    type: block.type,
    heading: block.heading ?? '',
    text: block.text ?? '',
    imageId: block.imageId ?? '',
    imageAlt: block.imageAlt ?? '',
    images: (block.images ?? []).map(({ imageId, alt }) => ({ imageId, alt })),
    productIds: block.productIds ?? [],
    channelIds: block.channelIds ?? [],
  })),
})

const filled = <Item>(items: Item[]) => (items.length > 0 ? items : undefined)

/** The API replaces the whole draft, and refuses an empty field that could have been left out. */
export const toContent = ({
  palette,
  logoImageId,
  bannerImageId,
  blocks,
}: StorefrontValues): Content => ({
  schemaVersion,
  theme: {
    palette,
    logoImageId: logoImageId || undefined,
    bannerImageId: bannerImageId || undefined,
  },
  blocks: blocks.map((block) => ({
    id: block.id,
    type: block.type,
    schemaVersion,
    heading: block.heading || undefined,
    text: block.text || undefined,
    imageId: block.imageId || undefined,
    imageAlt: (block.imageId && block.imageAlt) || undefined,
    images: filled(block.images),
    productIds: filled(block.productIds),
    channelIds: filled(block.channelIds),
  })),
})

/** The same text for the same content, whether it comes from the form or from the server. */
export const fingerprint = (content: Content) => JSON.stringify(toContent(toValues(content)))
