import { Button, Spinner } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { useCallback } from 'react'
import { imageQuery, type ListingId } from './queries'

/** A private image of a submitted version. */
export function Picture({
  listing,
  revisionId,
  imageId,
  name,
}: {
  listing: ListingId
  revisionId: string
  imageId: string
  name: string
}) {
  const { data, isPending, isFetching, refetch } = useQuery(
    imageQuery(listing, revisionId, imageId),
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
    <div className="grid size-60 max-w-full shrink-0 place-items-center overflow-clip rounded-thumb border bg-ivory-cream text-center text-sm">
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
