import type { CSSProperties } from 'react'

/** A pack that stands on a floor. The place sets `--pack`, the height of a full bag. The name stands beside it. */
export const Pack = ({
  src,
  scale = 1,
  isEager = false,
}: {
  src: string
  /** The height beside a full coffee bag. Covers of products have the empty space above a smaller pack in the image. */
  scale?: number
  isEager?: boolean
}) => (
  <img
    src={src}
    alt=""
    loading={isEager ? 'eager' : 'lazy'}
    className="pack standing"
    style={{ '--scale': scale } as CSSProperties}
  />
)
