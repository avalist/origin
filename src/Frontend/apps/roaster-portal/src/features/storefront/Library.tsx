import { ErrorAlert, LoadState } from '@origin/account'
import { Button, ConfirmDialog, Panel, Status } from '@origin/ui'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Trash2 } from 'lucide-react'
import { useRef, useState } from 'react'
import { api } from '../../shared/api'
import { UploadImage } from '../../shared/UploadImage'
import { imageName } from './ImageChoice'
import { storefrontErrors } from './labels'
import { libraryQuery } from './queries'
import { StorefrontImage } from './StorefrontImage'

/** The images of the brand. Adding and removing one takes effect at once and does not touch the draft. */
export function Library({
  isUsed,
  isLocked,
  onNotice,
}: {
  /** Whether the form uses an image, saved or not. */
  isUsed: (imageId: string) => boolean
  /** While the draft is saved, which can start to use an image. */
  isLocked: boolean
  onNotice: (message: string) => void
}) {
  const client = useQueryClient()
  const heading = useRef<HTMLHeadingElement>(null)
  const focusHeading = () => heading.current?.focus()
  const library = useQuery(libraryQuery)
  const { images, limit = 0 } = library.data ?? {}
  const [removing, setRemoving] = useState<{ id: string; name: string }>()
  // Also after a failure, because the change can have been applied although no answer arrived.
  const refresh = () => client.invalidateQueries({ queryKey: libraryQuery.queryKey })

  const upload = useMutation({
    mutationFn: (file: File) =>
      api.uploadForm('/api/v1/brand/storefront/images', { form: { file, rightsConfirmed: true } }),
    onSuccess: () => onNotice('เพิ่มภาพในคลังแล้ว'),
    onSettled: async () => {
      await refresh()
      focusHeading()
    },
  })
  const remove = useMutation({
    mutationFn: (imageId: string) =>
      api.delete('/api/v1/brand/storefront/images/{imageId}', { path: { imageId } }),
    onSuccess: () => onNotice('นำภาพออกจากคลังแล้ว'),
    onSettled: refresh,
  })

  return (
    <Panel
      title="คลังภาพ"
      headingRef={heading}
      aside={images && <span className="text-sm">{`${images.length} จาก ${limit} ภาพ`}</span>}
    >
      <ErrorAlert error={upload.error ?? remove.error} texts={storefrontErrors} />
      <LoadState query={library} loading="กำลังโหลดคลังภาพ" texts={storefrontErrors} />
      {images?.length === 0 && (
        <p className="text-muted-foreground">คลังยังไม่มีภาพ อัปโหลดก่อน แล้วเลือกใช้ในธีมหรือบล็อกได้</p>
      )}
      {!!images?.length && (
        <ul
          aria-label="คลังภาพ"
          className="grid grid-cols-[repeat(auto-fill,minmax(8rem,1fr))] gap-x-4 gap-y-5"
        >
          {images.map(({ id, inUse }) => {
            const name = imageName(images, id)
            const isInForm = isUsed(id)
            return (
              <li key={id} className="space-y-1.5">
                <StorefrontImage imageId={id} name={name} size="aspect-square w-full" />
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <span className="font-medium">{name}</span>
                  {inUse || isInForm ? (
                    <Status tone="ok">ใช้อยู่</Status>
                  ) : (
                    <Status tone="idle">ไม่ได้ใช้</Status>
                  )}
                </div>
                {inUse && !isInForm ? (
                  <p className="text-sm text-muted-foreground">บันทึกฉบับร่างก่อน จึงจะนำภาพนี้ออกได้</p>
                ) : (
                  !isInForm && (
                    <Button
                      variant="quiet"
                      size="small"
                      aria-label={`นำออก – ${name}`}
                      disabled={isLocked || remove.isPending}
                      onClick={() => {
                        upload.reset()
                        remove.reset()
                        setRemoving({ id, name })
                      }}
                    >
                      <Trash2 />
                      นำออก
                    </Button>
                  )
                )}
              </li>
            )
          })}
        </ul>
      )}
      {images &&
        (images.length < limit || upload.isPending ? (
          <UploadImage
            uploading={upload.isPending ? upload.variables : undefined}
            note={`เก็บได้ไม่เกิน ${limit} ภาพ`}
            onUpload={(file, onDone) => {
              remove.reset()
              upload.mutate(file, { onSuccess: onDone })
            }}
          />
        ) : (
          <p className="text-muted-foreground">ครบ {limit} ภาพแล้ว นำภาพที่ไม่ใช้ออกก่อนจึงจะเพิ่มได้</p>
        ))}
      <ConfirmDialog
        open={!!removing}
        title={`นำ${removing?.name ?? 'ภาพ'}ออกจากคลังใช่ไหม`}
        action="นำภาพออก"
        cancel="เก็บภาพไว้"
        onCancel={() => setRemoving(undefined)}
        onConfirm={() => {
          if (removing) remove.mutate(removing.id)
          setRemoving(undefined)
        }}
        onClosed={focusHeading}
      >
        <p>ภาพจะหายจากคลังทันทีและเรียกคืนไม่ได้ หากต้องการใช้อีก ต้องอัปโหลดใหม่</p>
      </ConfirmDialog>
    </Panel>
  )
}
