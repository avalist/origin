import type { CampaignView, StorefrontView } from '@origin/storefront-view'

/** Marks a picture that comes with the portal, for a page that a shop has not filled in yet. */
export const samplePrefix = 'sample-'

export const imageUrl = (imageId: string) =>
  imageId.startsWith(samplePrefix)
    ? `/samples/${imageId.slice(samplePrefix.length)}.webp`
    : `/api/v1/brand/storefront/images/${imageId}`

/** What the live page shows. The page around the frame sends it, saved or not. */
export interface FramePage {
  view: StorefrontView
  /** The parts that can be edited, by block ID or `headerPart`. Left out, the page looks as it does to customers. */
  parts?: Readonly<Record<string, EditablePart>>
}

/** A campaign in its place on the home page. */
export interface CampaignFramePage {
  campaign: CampaignView
}

export interface EditablePart {
  /** The text of the button that opens the fields, such as `แก้เรื่องของร้าน`. */
  action: string
  /** What the part still needs before customers see it. */
  missing?: string
  /** The part holds nothing yet, so its place shows only `missing`. */
  isBlank?: boolean
  /** Its fields are open now. */
  isOpen?: boolean
}

/** To the frame. Without a page, the frame shows nothing. `scale` is how much smaller than life the frame is drawn. */
export interface FrameUpdate {
  type: 'storefront-page'
  page: FramePage | CampaignFramePage | null
  scale: number
}

/** From the frame. It asks for the page when it opens and when the browser brings it back from memory. */
export type FrameReport =
  { type: 'storefront-ready' } | { type: 'storefront-press'; partId: string }

/** Only the other side of this frame counts, and only while it is on our own address. */
export function readMessage<Message extends { type: string }>(
  { data, origin, source }: MessageEvent<unknown>,
  from: Window | null | undefined,
) {
  if (!from || source !== from || origin !== window.location.origin) return undefined
  const isOurs =
    typeof data === 'object' &&
    data !== null &&
    'type' in data &&
    typeof data.type === 'string' &&
    data.type.startsWith('storefront-')
  return isOurs ? (data as Message) : undefined
}

export const sendMessage = (to: Window, message: FrameUpdate | FrameReport) =>
  to.postMessage(message, window.location.origin)
