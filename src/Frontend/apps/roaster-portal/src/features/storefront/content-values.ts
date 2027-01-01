import type { StorefrontBlock, StorefrontView } from '@origin/storefront-view'
import { samplePrefix } from '../../shared/frame-messages'
import { textProblems } from './labels'
import type { Channel, Content, Product, StorefrontDraft } from './queries'

const partTypes = ['hero', 'story', 'gallery', 'products', 'announcement', 'contact'] as const
export type PartType = (typeof partTypes)[number]
/** What can be opened in the editor. The logo and the banner are with the greeting. */
export type SectionId = PartType | 'colors'

/** A template decides the order and what is hidden at first, and nothing else. */
const templates = {
  products: {
    order: ['announcement', 'hero', 'products', 'story', 'gallery', 'contact'],
    hiddenAtFirst: ['announcement', 'gallery'],
  },
  story: {
    order: ['announcement', 'hero', 'story', 'products', 'gallery', 'contact'],
    hiddenAtFirst: ['announcement', 'gallery'],
  },
  gallery: {
    order: ['announcement', 'hero', 'gallery', 'products', 'story', 'contact'],
    hiddenAtFirst: ['announcement', 'story'],
  },
} satisfies Record<string, { order: PartType[]; hiddenAtFirst: PartType[] }>
export type TemplateCode = keyof typeof templates

export const isTemplate = (code: string | null | undefined): code is TemplateCode =>
  !!code && Object.hasOwn(templates, code)

export const listLimits = { images: { min: 2, max: 8 }, productIds: 12, channelIds: 8 }
export const altLength = 150
const headingLength = 80
/** The parts whose texts a brand writes. The others get their heading from the page. */
export const textLengths = {
  hero: { heading: headingLength, text: 300 },
  story: { heading: headingLength, text: 3000 },
  announcement: { text: 200 },
}
const schemaVersion = 1

/** Every part has all the fields, and those that it does not use stay empty. */
export interface PartValues {
  id: string
  isHidden: boolean
  heading: string
  text: string
  imageId: string
  imageAlt: string
  images: { imageId: string; alt: string }[]
  productIds: string[]
  channelIds: string[]
}

/** What the editor holds. A text or a choice that is not made is empty. */
export interface StorefrontValues {
  template: TemplateCode
  palette: string
  logoImageId: string
  bannerImageId: string
  parts: Record<PartType, PartValues>
}

const emptyPart = (): PartValues => ({
  id: crypto.randomUUID(),
  isHidden: false,
  heading: '',
  text: '',
  imageId: '',
  imageAlt: '',
  images: [],
  productIds: [],
  channelIds: [],
})

const mapParts = (read: (type: PartType) => PartValues) =>
  Object.fromEntries(partTypes.map((type) => [type, read(type)])) as Record<PartType, PartValues>

/** The first block of a type. A heading that the editor has no field for is left out, because nobody could change it. */
function readPart({ blocks }: Content, type: PartType): PartValues | undefined {
  const block = blocks.find((other) => other.type === type)
  return (
    block && {
      id: block.id,
      isHidden: block.hidden ?? false,
      heading: (type in textLengths && block.heading) || '',
      text: block.text ?? '',
      imageId: block.imageId ?? '',
      imageAlt: block.imageAlt ?? '',
      images: (block.images ?? []).map(({ imageId, alt }) => ({ imageId, alt })),
      productIds: block.productIds ?? [],
      channelIds: block.channelIds ?? [],
    }
  )
}

const readTheme = ({ theme }: Content) => ({
  palette: theme.palette,
  logoImageId: theme.logoImageId ?? '',
  bannerImageId: theme.bannerImageId ?? '',
})

/** What a draft holds, once a template was chosen for it. */
export const toValues = (content: Content): StorefrontValues | undefined =>
  isTemplate(content.theme.template)
    ? {
        ...readTheme(content),
        template: content.theme.template,
        // A part that is not stored is one that was hidden while it held nothing.
        parts: mapParts(
          (type) => readPart(content, type) ?? { ...emptyPart(), isHidden: type !== 'hero' },
        ),
      }
    : undefined

/** Whether this version of the portal knows all that the draft holds. Saving would lose the rest. */
export const isKnown = ({ theme, blocks }: Content) =>
  (!theme.template || isTemplate(theme.template)) &&
  blocks.every(({ type }) => (partTypes as readonly string[]).includes(type))

/** How many blocks of a draft from before templates have no place, because each part exists once. */
export const countLeftOut = ({ blocks }: Content) =>
  blocks.length - new Set(blocks.map(({ type }) => type)).size

/** What a shop starts with. The system already knows its name, its products and its channels. */
export function startValues(
  { content, publicName }: StorefrontDraft,
  products: readonly Product[],
  channels: readonly Channel[],
): Omit<StorefrontValues, 'template'> {
  const greeting = `ยินดีต้อนรับสู่${publicName}`
  const ids = (items: readonly { id: string }[], max: number) =>
    items.slice(0, max).map(({ id }) => id)
  const known: Partial<Record<PartType, Partial<PartValues>>> = {
    hero: { heading: greeting.length > headingLength ? 'ยินดีต้อนรับ' : greeting },
    products: { productIds: ids(products, listLimits.productIds) },
    contact: { channelIds: ids(channels, listLimits.channelIds) },
  }
  return {
    ...readTheme(content),
    parts: mapParts((type) => readPart(content, type) ?? { ...emptyPart(), ...known[type] }),
  }
}

/** Keeps all content. A part that is complete and shown stays shown. */
export const withTemplate = (
  values: Omit<StorefrontValues, 'template'>,
  template: TemplateCode,
): StorefrontValues => {
  const hiddenAtFirst: readonly PartType[] = templates[template].hiddenAtFirst
  return {
    ...values,
    template,
    parts: mapParts((type) => {
      const part = values.parts[type]
      const stays = !part.isHidden && !missingIn(type, part)
      return { ...part, isHidden: hiddenAtFirst.includes(type) && !stays }
    }),
  }
}

export const withPart = (
  values: StorefrontValues,
  type: PartType,
  change: Partial<PartValues>,
): StorefrontValues => ({
  ...values,
  parts: { ...values.parts, [type]: { ...values.parts[type], ...change } },
})

/** The order of the list. What is always shown comes first, and an announcement is rare. */
export const sectionOrder = (template: TemplateCode): SectionId[] => [
  'hero',
  'colors',
  ...templates[template].order.filter((type) => type !== 'hero' && type !== 'announcement'),
  'announcement',
]

/** What a part still needs before customers can see it, in one sentence. */
export function missingIn(type: PartType, part: PartValues): string | undefined {
  const has = (text: string) => text.trim() !== ''
  switch (type) {
    case 'hero':
      return has(part.heading) ? undefined : 'เขียนคำทักทาย'
    case 'story':
      if (!has(part.heading) || !has(part.text)) return 'เขียนหัวข้อและเรื่องของร้าน'
      return part.imageId && !has(part.imageAlt) ? 'บอกว่าในภาพมีอะไร' : undefined
    case 'gallery': {
      const left = listLimits.images.min - part.images.length
      if (left > 0) return `ใส่ภาพอีก ${left} ภาพ`
      return part.images.every(({ alt }) => has(alt)) ? undefined : 'บอกว่าในแต่ละภาพมีอะไร'
    }
    case 'products':
      return part.productIds.length > 0 ? undefined : 'เลือกสินค้าอย่างน้อย 1 รายการ'
    case 'announcement':
      return has(part.text) ? undefined : 'เขียนประกาศ'
    case 'contact':
      return part.channelIds.length > 0 ? undefined : 'เลือกอย่างน้อย 1 ช่องทาง'
  }
}

/** How many parts are shown but not finished. */
export const countUnfinished = ({ parts }: StorefrontValues) =>
  partTypes.filter((type) => !parts[type].isHidden && missingIn(type, parts[type])).length

/** Where something is wrong: `palette`, `logoImageId`, `bannerImageId`, or a part and its field. */
export type Problems = Readonly<Record<string, string>>

export const sectionOf = (field: string): SectionId => {
  const [first] = field.split('.')
  if (first === 'palette') return 'colors'
  return partTypes.find((type) => type === first) ?? 'hero'
}

/** What keeps the page from being saved, also in hidden parts. Mirrors the server's rules, which decide. */
export function findProblems({ parts }: StorefrontValues): Problems {
  const problems: Record<string, string> = {}
  const check = (field: string, value: string, max: number, hasLines = false) => {
    const text = value.trim()
    if (text.length > max) problems[field] = textProblems.tooLong(max)
    else if (/<[a-z/!?]|[\p{Cc}\u2028\u2029]/iu.test(hasLines ? text.replaceAll('\n', '') : text))
      problems[field] = textProblems.markup
  }
  for (const type of ['hero', 'story'] as const) {
    check(`${type}.heading`, parts[type].heading, textLengths[type].heading)
    check(`${type}.text`, parts[type].text, textLengths[type].text, true)
  }
  check('announcement.text', parts.announcement.text, textLengths.announcement.text, true)
  check('story.imageAlt', parts.story.imageAlt, altLength)
  parts.gallery.images.forEach(({ alt }, index) =>
    check(`gallery.images.${index}.alt`, alt, altLength),
  )
  return problems
}

/** The server writes `theme.palette` and `blocks[0].images[1].alt`, and the editor `palette` and `gallery.images.1.alt`. */
export function toField(name: string, { blocks }: Content) {
  if (name.startsWith('theme.')) return name.slice('theme.'.length)
  const [, index, rest] = /^blocks\[(\d+)\]\.(.+)$/.exec(name) ?? []
  const type = blocks[Number(index)]?.type
  if (!type || !rest) return undefined
  // A list of products or channels shows what is wrong once.
  return `${type}.${rest.replace(/^(productIds|channelIds)\[\d+\]$/, '$1').replace(/\[(\d+)\]/g, '.$1')}`
}

/** Where the page uses an image. */
export const usesImage = (
  { logoImageId, bannerImageId, parts }: StorefrontValues,
  imageId: string,
) =>
  [logoImageId, bannerImageId, parts.story.imageId].includes(imageId) ||
  parts.gallery.images.some((image) => image.imageId === imageId)

export const withoutImage = (values: StorefrontValues, imageId: string): StorefrontValues => {
  if (!usesImage(values, imageId)) return values
  const keep = (id: string) => (id === imageId ? '' : id)
  const { story, gallery } = values.parts
  return {
    ...values,
    logoImageId: keep(values.logoImageId),
    bannerImageId: keep(values.bannerImageId),
    parts: {
      ...values.parts,
      story: story.imageId === imageId ? { ...story, imageId: '', imageAlt: '' } : story,
      gallery: {
        ...gallery,
        images: gallery.images.filter((image) => image.imageId !== imageId),
      },
    },
  }
}

const filled = <Item>(items: Item[]) => (items.length > 0 ? items : undefined)

/** The API replaces the whole draft, and refuses an empty field that could have been left out. */
export function toContent(values: StorefrontValues): Content {
  const blocks = templates[values.template].order.map((type) => {
    const part = values.parts[type]
    const imageAlt = part.imageAlt.trim()
    return {
      id: part.id,
      type,
      schemaVersion,
      heading: part.heading.trim() || undefined,
      text: part.text.trim() || undefined,
      imageId: part.imageId || undefined,
      imageAlt: (part.imageId && imageAlt) || undefined,
      images: filled(part.images.map(({ imageId, alt }) => ({ imageId, alt: alt.trim() }))),
      productIds: filled(part.productIds),
      channelIds: filled(part.channelIds),
      hidden: part.isHidden || undefined,
    }
  })
  return {
    schemaVersion,
    theme: {
      palette: values.palette,
      logoImageId: values.logoImageId || undefined,
      bannerImageId: values.bannerImageId || undefined,
      template: values.template,
    },
    // `toValues` reads a part that is not there as hidden and empty.
    blocks: blocks.filter(
      ({ hidden, text, heading, imageId, images, productIds, channelIds }) =>
        !hidden || text || heading || imageId || images || productIds || channelIds,
    ),
  }
}

/** The same text for the same page. The IDs of parts are left out, because a new part gets one without being changed. */
export const fingerprint = (values: StorefrontValues | undefined) => {
  if (!values) return undefined
  const { theme, blocks } = toContent(values)
  return JSON.stringify([theme, blocks.map((block) => ({ ...block, id: undefined }))])
}

interface ShopFacts {
  publicName: string
  /** What qualifies now. Anything else that was chosen is left out of the page. */
  products: readonly Product[]
  channels: readonly Channel[]
}

/** The page of these values, with parts that are not finished and without parts that are hidden. */
export const toView = (
  { template, palette, logoImageId, bannerImageId, parts }: StorefrontValues,
  { publicName, products, channels }: ShopFacts,
): StorefrontView => ({
  publicName,
  theme: { palette, logoImageId, bannerImageId },
  blocks: templates[template].order
    .filter((type) => !parts[type].isHidden)
    .map((type): StorefrontBlock => {
      const part = parts[type]
      return {
        id: part.id,
        type,
        heading: part.heading.trim() || null,
        text: part.text.trim() || null,
        imageId: part.imageId || null,
        imageAlt: part.imageAlt || null,
        images: part.images,
        products: qualified(part.productIds, products),
        channels: qualified(part.channelIds, channels),
      }
    }),
})

export const qualified = <Item extends { id: string }>(
  ids: readonly string[],
  items: readonly Item[],
) =>
  ids.flatMap((id) => {
    const item = items.find((other) => other.id === id)
    return item ? [item] : []
  })

/** Whether a part would show nothing at all. */
export const isBlank = ({
  type,
  heading,
  text,
  imageId,
  images,
  products,
  channels,
}: StorefrontBlock) => {
  if (type === 'products') return !products?.length
  if (type === 'contact') return !channels?.length
  if (type === 'gallery') return !images?.length
  return !heading && !text && !imageId
}

/**
 * Pictures and words for the small pages where a template is chosen. They are never saved. The photos are from Pexels,
 * as `site/assets/img` records.
 */
export function withSamples(values: StorefrontValues): StorefrontValues {
  const { hero, story, gallery } = values.parts
  const shown = {
    ...values,
    bannerImageId: values.bannerImageId || `${samplePrefix}blue-roastery`,
    parts: { ...values.parts, hero: { ...hero, text: hero.text || 'แนะนำร้านของคุณสั้น ๆ ตรงนี้' } },
  }
  if (!story.isHidden && missingIn('story', story))
    shown.parts.story = {
      ...story,
      heading: 'เรื่องของร้านคุณ',
      text: 'เล่าว่าร้านเริ่มมาอย่างไร\nและตั้งใจทำอะไร',
      imageId: `${samplePrefix}hands`,
    }
  if (!gallery.isHidden && missingIn('gallery', gallery))
    shown.parts.gallery = {
      ...gallery,
      images: ['pour-over', 'cupping-table', 'hands'].map((name) => ({
        imageId: samplePrefix + name,
        alt: '',
      })),
    }
  return shown
}
