import { APIError } from 'payload'

/** The palette codes. They are permanent. */
const palettes = ['cream', 'stone', 'indigo', 'straw', 'forest']
const schemaVersion = 1
const maxBlocks = 12
const onlyOnce = ['hero', 'contact']

export const uuidPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/
/** The start of a tag, a closing tag, a comment or a declaration. `a < b` and `<3` are ordinary text. */
const tagPattern = /<[a-z/!?]/i
/** Control characters, and the two Unicode line breaks. An ordinary line break is allowed where a field says so. */
const controlPattern = /[\p{Cc}\u2028\u2029]/u

/** Checks a value and returns what to store. `undefined` means that the field was not sent. */
type Rule = (value: unknown, path: string) => unknown
type Fields = Record<string, Rule>

function refuse(path: string): never {
  // Names the field and never repeats what was sent.
  throw new APIError('The content is not valid.', 400, { path }, true)
}

const uuid: Rule = (value, path) =>
  typeof value === 'string' && uuidPattern.test(value) ? value : refuse(path)

const oneOf =
  (...allowed: unknown[]): Rule =>
  (value, path) =>
    allowed.includes(value) ? value : refuse(path)

/** Lengths count UTF-16 units, as .NET does. */
const text =
  (maxLength: number, { lines = false } = {}): Rule =>
  (value, path) => {
    if (typeof value !== 'string' || !value.trim() || value.length > maxLength) return refuse(path)
    const checked = lines ? value.replaceAll('\n', '') : value
    // PostgreSQL cannot store half of a surrogate pair.
    if (controlPattern.test(checked) || tagPattern.test(value) || !value.isWellFormed())
      return refuse(path)
    return value
  }

/**
 * Stores an explicit null for a field that was not sent. Without it Payload keeps the value of the previous version,
 * so a removed logo or heading would come back.
 */
const optional =
  (rule: Rule): Rule =>
  (value, path) =>
    value === undefined ? null : rule(value, path)

const closed =
  (fields: Fields): Rule =>
  (value, path) => {
    if (typeof value !== 'object' || value === null || Array.isArray(value)) return refuse(path)
    if (Object.keys(value).some((key) => !Object.hasOwn(fields, key))) return refuse(path)
    const sent = value as Record<string, unknown>
    return Object.fromEntries(
      Object.entries(fields).map(([name, rule]) => [
        name,
        rule(sent[name], path ? `${path}.${name}` : name),
      ]),
    )
  }

/** `key` gives what must differ between the items. */
const list =
  (min: number, max: number, item: Rule, key: (item: unknown) => unknown = (item) => item): Rule =>
  (value, path) => {
    if (!Array.isArray(value) || value.length < min || value.length > max) return refuse(path)
    const items = value.map((each, index) => item(each, `${path}[${index}]`))
    return new Set(items.map(key)).size === items.length ? items : refuse(path)
  }

const alt = text(150)

/** Never delete a type or a field. Refuse a retired one here and keep it in the collection, so old versions can be read. */
const blocks: Record<string, Fields> = {
  hero: { heading: text(80), text: optional(text(300, { lines: true })) },
  story: {
    heading: text(80),
    text: text(3000, { lines: true }),
    imageId: optional(uuid),
    imageAlt: optional(alt),
  },
  gallery: {
    heading: optional(text(80)),
    images: list(2, 8, closed({ imageId: uuid, alt }), (image) => (image as Image).imageId),
  },
  products: { heading: optional(text(80)), productIds: list(1, 12, uuid) },
  announcement: { text: text(200, { lines: true }) },
  contact: { heading: optional(text(80)), channelIds: list(1, 8, uuid) },
}

type Image = { imageId: string }
type Block = { id: string; blockType: string; imageId?: unknown; imageAlt?: unknown }

const block: Rule = (value, path) => {
  const type = (value as Block | null | undefined)?.blockType
  if (typeof type !== 'string' || !Object.hasOwn(blocks, type)) return refuse(path)
  const checked = closed({
    id: uuid,
    blockType: oneOf(type),
    schemaVersion: oneOf(schemaVersion),
    ...blocks[type],
  })(value, path) as Block
  // An image and its alternative text come together.
  if (type === 'story' && (checked.imageId === null) !== (checked.imageAlt === null))
    return refuse(`${path}.imageAlt`)
  return checked
}

const content = closed({
  brandId: uuid,
  saveId: uuid,
  schemaVersion: oneOf(schemaVersion),
  theme: closed({
    palette: oneOf(...palettes),
    logoImageId: optional(uuid),
    bannerImageId: optional(uuid),
  }),
  blocks: list(0, maxBlocks, block, (item) => (item as Block).id),
})

/** The same rules as in .NET, except whether a reference exists and belongs to the brand. Only .NET knows that. */
export function checkContent(value: unknown) {
  const checked = content(value, '') as { blocks: Block[] }
  for (const type of onlyOnce) {
    if (checked.blocks.filter(({ blockType }) => blockType === type).length > 1) refuse('blocks')
  }
  return checked
}
