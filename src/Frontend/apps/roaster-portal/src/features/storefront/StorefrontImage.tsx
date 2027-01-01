import { Button } from '@origin/ui'
import { useState } from 'react'
import { imageUrl } from '../../shared/frame-messages'

/** A picture of the library. It loads once it comes near the screen, because a library can hold many large files. */
export function StorefrontImage({
  imageId,
  name,
  size = 'size-24',
}: {
  imageId: string
  /** Empty where the text beside it already says which image it is. */
  name: string
  size?: string
}) {
  const [hasFailed, setHasFailed] = useState(false)
  return (
    <div
      className={`grid ${size} shrink-0 place-items-center overflow-clip rounded-thumb border bg-ivory-cream text-center text-sm`}
    >
      {hasFailed ? (
        <Button
          variant="quiet"
          size="small"
          aria-label={`เปิดภาพไม่ได้ ลองอีกครั้ง${name && ` – ${name}`}`}
          onClick={() => setHasFailed(false)}
        >
          ลองอีกครั้ง
        </Button>
      ) : (
        <img
          src={imageUrl(imageId)}
          alt={name}
          loading="lazy"
          className="size-full object-contain"
          onError={() => setHasFailed(true)}
        />
      )}
    </div>
  )
}
