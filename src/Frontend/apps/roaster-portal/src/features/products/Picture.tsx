import { Button, Spinner } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { useCallback } from 'react'
import { imageQuery } from './queries'

/** A private image of the draft or, with `revisionId`, of a submitted version. */
export function Picture({
  productId,
  revisionId,
  imageId,
  name,
  size = 'size-24',
}: {
  productId: string
  revisionId?: string
  imageId: string
  name: string
  size?: string
}) {
  const { data, isPending, isFetching, refetch } = useQuery(
    imageQuery(productId, imageId, revisionId),
  )
  const show = useCallback(
    (element: HTMLImageElement | null) => {
      if (!element || !data) return
      const url = URL.createObjectURL(data)
      element.src = url
      return () => URL.revokeObjectURL(url)
    },
    [data],
  )
  return (
    <div
      className={`grid ${size} shrink-0 place-items-center overflow-clip rounded-thumb border bg-ivory-cream text-center text-sm`}
    >
      {data ? (
        <img ref={show} alt={name} className="size-full object-contain" />
      ) : isPending ? (
        <Spinner>กำลังโหลด</Spinner>
      ) : (
        <Button
          variant="quiet"
          size="small"
          aria-label={`เปิดภาพไม่ได้ ลองอีกครั้ง – ${name}`}
          loading={isFetching}
          onClick={() => void refetch()}
        >
          ลองอีกครั้ง
        </Button>
      )}
    </div>
  )
}
