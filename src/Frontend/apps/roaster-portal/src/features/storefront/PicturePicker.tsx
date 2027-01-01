import { ErrorAlert, LoadState } from '@origin/account'
import { Alert, Button, ConfirmDialog, Spinner } from '@origin/ui'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Images, Trash2, Upload, X } from 'lucide-react'
import { useEffect, useEffectEvent, useId, useRef, useState, type ReactNode } from 'react'
import { api } from '../../shared/api'
import { imageFileProblem } from '../../shared/image-file'
import { imageUrl } from '../../shared/frame-messages'
import { storefrontErrors } from './labels'
import { libraryQuery } from './queries'

/**
 * Adds a picture where it is used, from the person's device or from the earlier ones. Nothing is uploaded before the
 * person confirms the right to use that file.
 */
export function PicturePicker({
  picture,
  hint,
  context,
  action,
  used,
  full,
  isInPage,
  onPick,
  onClear,
  onDeleted,
  focusNext,
}: {
  /** What is there now, beside the buttons. */
  picture?: ReactNode
  hint?: string
  /** What the picture is for, for screen readers. */
  context: string
  action: string
  /** Pictures that cannot be picked again here. */
  used: readonly string[]
  /** Why no more can be added. */
  full?: string
  /** Whether the page uses a picture, saved or not. */
  isInPage: (imageId: string) => boolean
  onPick: (imageId: string) => void
  onClear?: () => void
  /** A picture is gone for good, so nothing can go back to it. */
  onDeleted: (imageId: string) => void
  /** Where to continue once a picture is in place. */
  focusNext?: () => void
}) {
  const client = useQueryClient()
  const trayId = useId()
  const root = useRef<HTMLDivElement>(null)
  const input = useRef<HTMLInputElement>(null)
  const pick = useRef<HTMLButtonElement>(null)
  const confirm = useRef<HTMLButtonElement>(null)
  const [chosen, setChosen] = useState<{ file: File; url: string }>()
  const [refused, setRefused] = useState('')
  const [isTrayOpen, setIsTrayOpen] = useState(false)
  const { data: library } = useQuery(libraryQuery)
  const isLibraryFull = !!library && library.images.length >= library.limit

  useEffect(() => {
    if (!chosen) return
    confirm.current?.focus()
    return () => URL.revokeObjectURL(chosen.url)
  }, [chosen])

  /** Runs once the picture has its place on the page. */
  const [placed, setPlaced] = useState(0)
  const continueAfter = useEffectEvent(() => (focusNext ?? (() => pick.current?.focus()))())
  useEffect(() => {
    if (placed > 0) continueAfter()
  }, [placed])
  const place = (imageId: string) => {
    // Someone who went on elsewhere during the upload stays there.
    const isHere = root.current?.contains(document.activeElement)
    onPick(imageId)
    setChosen(undefined)
    setIsTrayOpen(false)
    if (isHere) setPlaced((count) => count + 1)
  }

  const upload = useMutation({
    mutationFn: (file: File) =>
      api.uploadForm('/api/v1/brand/storefront/images', { form: { file, rightsConfirmed: true } }),
    onSuccess: ({ id }) => place(id),
    // Also after a failure, because the picture can have been stored although no answer arrived.
    onSettled: () => void client.invalidateQueries({ queryKey: libraryQuery.queryKey }),
  })

  const choose = (file?: File) => {
    if (!file) return
    const problem = imageFileProblem(file)
    upload.reset()
    setIsTrayOpen(false)
    setRefused(problem ?? '')
    setChosen(problem ? undefined : { file, url: URL.createObjectURL(file) })
  }

  return (
    <div ref={root} className="space-y-3">
      <input
        ref={input}
        type="file"
        hidden
        aria-label={`ไฟล์ภาพ – ${context}`}
        accept="image/jpeg,image/png"
        onChange={(event) => {
          choose(event.target.files?.[0])
          // The same file can be chosen again after a failure.
          event.target.value = ''
        }}
      />
      <div className="flex items-start gap-3">
        {picture}
        <div className="min-w-0 flex-1 space-y-2">
          {' '}
          {full ? (
            <p className="text-sm text-muted-foreground">{full}</p>
          ) : (
            <div className="flex flex-wrap gap-2">
              <Button
                ref={pick}
                variant="quiet"
                size="small"
                aria-label={`${action} – ${context}`}
                disabled={upload.isPending}
                onClick={() => {
                  if (isLibraryFull) {
                    setRefused(storefrontErrors.image_limit!)
                    setIsTrayOpen(true)
                  } else input.current?.click()
                }}
              >
                <Upload />
                {action}
              </Button>
              <Button
                variant="quiet"
                size="small"
                aria-label={`ภาพที่เคยใช้ – ${context}`}
                aria-expanded={isTrayOpen}
                aria-controls={isTrayOpen ? trayId : undefined}
                disabled={upload.isPending}
                onClick={() => {
                  setChosen(undefined)
                  setRefused('')
                  setIsTrayOpen(!isTrayOpen)
                }}
              >
                <Images />
                ภาพที่เคยใช้
              </Button>
              {onClear && (
                <Button
                  variant="quiet"
                  size="small"
                  aria-label={`เอาออก – ${context}`}
                  disabled={upload.isPending}
                  onClick={() => {
                    onClear()
                    pick.current?.focus()
                  }}
                >
                  <X />
                  เอาออก
                </Button>
              )}
            </div>
          )}
          {hint && <p className="text-sm text-muted-foreground">{hint}</p>}
        </div>
      </div>
      {refused && <Alert>{refused}</Alert>}
      {chosen && (
        <div className="space-y-3 rounded-thumb bg-ivory-cream p-3">
          <div className="flex items-center gap-3">
            <img
              src={chosen.url}
              alt="ภาพที่เลือก"
              className="size-20 shrink-0 rounded-thumb border bg-background object-contain"
            />
            <p>ภาพนี้เป็นของร้าน หรือร้านได้รับอนุญาตให้ใช้แล้วใช่ไหม</p>
          </div>
          <ErrorAlert error={upload.error} texts={storefrontErrors} />
          <div className="flex flex-wrap items-center gap-2">
            <Button
              ref={confirm}
              size="small"
              loading={upload.isPending}
              onClick={() => upload.mutate(chosen.file)}
            >
              ใช่ ใช้ภาพนี้
            </Button>
            <Button
              variant="quiet"
              size="small"
              disabled={upload.isPending}
              onClick={() => {
                setChosen(undefined)
                pick.current?.focus()
              }}
            >
              ยังไม่ใช้
            </Button>
            {upload.isPending && <Spinner>กำลังอัปโหลด อย่าปิดหน้านี้</Spinner>}
          </div>
        </div>
      )}
      {isTrayOpen && (
        <EarlierPictures
          id={trayId}
          context={context}
          used={used}
          isInPage={isInPage}
          onPick={place}
          onDeleted={(imageId) => {
            setRefused('')
            onDeleted(imageId)
          }}
        />
      )}
    </div>
  )
}

/** The library of the shop. A picture that nothing uses can be deleted here, because the library has a limit. */
function EarlierPictures({
  id: trayId,
  context,
  used,
  isInPage,
  onPick,
  onDeleted,
}: {
  id: string
  context: string
  used: readonly string[]
  isInPage: (imageId: string) => boolean
  onPick: (imageId: string) => void
  onDeleted: (imageId: string) => void
}) {
  const client = useQueryClient()
  const heading = useRef<HTMLParagraphElement>(null)
  const library = useQuery(libraryQuery)
  const { images, limit } = library.data ?? {}
  const [deleting, setDeleting] = useState<{ id: string; name: string }>()
  const remove = useMutation({
    mutationFn: (imageId: string) =>
      api.delete('/api/v1/brand/storefront/images/{imageId}', { path: { imageId } }),
    onSuccess: (_, imageId) => onDeleted(imageId),
    onSettled: () => client.invalidateQueries({ queryKey: libraryQuery.queryKey }),
  })
  // An image has no name of its own, so it is known by its place.
  const choices = images
    ?.map((image, index) => ({ ...image, name: `ภาพที่ ${index + 1}` }))
    .filter(({ id }) => !used.includes(id))

  return (
    <div id={trayId} className="space-y-3 rounded-thumb bg-ivory-cream p-3">
      <p ref={heading} tabIndex={-1} className="font-medium">
        กดภาพที่ต้องการใช้
        {images && (
          <span className="ml-2 text-sm font-normal text-muted-foreground">
            เก็บไว้ {images.length} จาก {limit} ภาพ
          </span>
        )}
      </p>
      <ErrorAlert error={remove.error} texts={storefrontErrors} />
      <LoadState query={library} loading="กำลังโหลดภาพ" texts={storefrontErrors} />
      {choices?.length === 0 && (
        <p className="text-muted-foreground">
          {images?.length ? 'ไม่มีภาพอื่นที่เคยใช้' : 'ยังไม่มีภาพที่เคยใช้'} เลือกภาพจากเครื่องได้เลย
        </p>
      )}
      {!!choices?.length && (
        <ul className="grid grid-cols-4 gap-2">
          {choices.map(({ id, inUse, name }) => (
            <li key={id} className="space-y-1 text-center text-sm">
              <button
                type="button"
                aria-label={`ใช้${name} – ${context}`}
                className="block w-full rounded-thumb outline-offset-2 hover:outline-2 hover:outline-foreground"
                onClick={() => onPick(id)}
              >
                <img
                  src={imageUrl(id)}
                  alt=""
                  loading="lazy"
                  className="aspect-square w-full rounded-thumb border bg-background object-contain"
                />
              </button>
              {isInPage(id) ? (
                <p className="text-muted-foreground">ใช้อยู่ในหน้า</p>
              ) : inUse ? (
                <p className="text-muted-foreground">บันทึกก่อนจึงลบได้</p>
              ) : (
                <Button
                  variant="quiet"
                  size="small"
                  className="w-full px-1"
                  aria-label={`ลบ${name}`}
                  disabled={remove.isPending}
                  onClick={() => {
                    remove.reset()
                    setDeleting({ id, name })
                  }}
                >
                  <Trash2 />
                  ลบ
                </Button>
              )}
            </li>
          ))}
        </ul>
      )}
      <ConfirmDialog
        open={!!deleting}
        title={`ลบ${deleting?.name ?? 'ภาพ'}ใช่ไหม`}
        action="ลบภาพ"
        cancel="เก็บภาพไว้"
        onCancel={() => setDeleting(undefined)}
        onConfirm={() => {
          if (deleting) remove.mutate(deleting.id)
          setDeleting(undefined)
        }}
        onClosed={() => heading.current?.focus()}
      >
        <p>ภาพจะหายทันทีและเรียกคืนไม่ได้ หากต้องการใช้อีก ต้องเลือกจากเครื่องใหม่</p>
      </ConfirmDialog>
    </div>
  )
}
