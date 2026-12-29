import { ErrorAlert } from '@origin/account'
import { Alert, Button, Checkbox, ConfirmDialog, Spinner } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { ArrowDown, ArrowUp, Trash2, Upload } from 'lucide-react'
import { useCallback, useEffect, useRef, useState } from 'react'
import { useWatch, type UseFormReturn } from 'react-hook-form'
import type { DraftValues } from './draft-values'
import { productErrors } from './labels'
import { imageQuery } from './queries'

const maxSize = 10 * 1024 * 1024
const maxImages = 10

/** The order and the cover are saved with the draft. Adding and removing an image takes effect at once. */
export function ImageFields({
  form,
  productId,
  uploading,
  error,
  onUpload,
  onRemove,
  focusSection,
}: {
  form: UseFormReturn<DraftValues>
  productId: string
  uploading?: File
  error: Error | null
  onUpload: (file: File, onDone: () => void) => void
  onRemove: (imageId: string) => void
  focusSection: () => void
}) {
  const [ids, cover] = useWatch({ control: form.control, name: ['imageIds', 'coverImageId'] })
  const list = useRef<HTMLUListElement>(null)
  const moved = useRef<{ id: string; step: 1 | -1 }>(undefined)
  const [announcement, setAnnouncement] = useState('')
  const [removing, setRemoving] = useState<{ id: string; name: string }>()

  // A row that moves loses focus. At the end of the list only the other direction is left.
  useEffect(() => {
    if (!moved.current) return
    const { id, step } = moved.current
    moved.current = undefined
    const button = (direction: number) =>
      list.current?.querySelector<HTMLButtonElement>(
        `[data-image="${id}"] [data-step="${direction}"]:not(:disabled)`,
      )
    ;(button(step) ?? button(-step))?.focus()
  }, [ids])

  const move = (index: number, step: 1 | -1) => {
    const id = ids[index]
    if (id === undefined) return
    const next = ids.filter((other) => other !== id)
    next.splice(index + step, 0, id)
    moved.current = { id, step }
    form.setValue('imageIds', next, { shouldDirty: true })
    setAnnouncement(`ย้ายไปเป็นภาพที่ ${index + step + 1} จาก ${ids.length}`)
  }

  return (
    <>
      <ErrorAlert error={error} texts={productErrors} />
      <p role="status" className="sr-only">
        {announcement}
      </p>
      {ids.length > 0 && (
        <ul ref={list} aria-label="รูปภาพของสินค้า" className="divide-y">
          {ids.map((id, index) => {
            const name = `ภาพที่ ${index + 1}`
            return (
              <li
                key={id}
                data-image={id}
                className="flex flex-wrap items-center gap-x-4 gap-y-2 py-3 first:pt-0"
              >
                <Picture productId={productId} imageId={id} name={name} />
                <div className="min-w-0 space-y-1">
                  <p className="font-medium">{name}</p>
                  <label className="flex min-h-9 items-center gap-2 pointer-coarse:min-h-11">
                    <input
                      type="radio"
                      name="cover"
                      aria-label={`ภาพปก – ${name}`}
                      className="size-4 accent-primary"
                      checked={id === cover}
                      onChange={() => form.setValue('coverImageId', id, { shouldDirty: true })}
                    />
                    ภาพปก
                  </label>
                </div>
                <div className="ml-auto flex flex-wrap gap-2">
                  <Button
                    variant="quiet"
                    size="small"
                    data-step={-1}
                    aria-label={`เลื่อนขึ้น – ${name}`}
                    disabled={index === 0}
                    onClick={() => move(index, -1)}
                  >
                    <ArrowUp />
                    เลื่อนขึ้น
                  </Button>
                  <Button
                    variant="quiet"
                    size="small"
                    data-step={1}
                    aria-label={`เลื่อนลง – ${name}`}
                    disabled={index === ids.length - 1}
                    onClick={() => move(index, 1)}
                  >
                    <ArrowDown />
                    เลื่อนลง
                  </Button>
                  <Button
                    variant="quiet"
                    size="small"
                    aria-label={`นำออก – ${name}`}
                    onClick={() => setRemoving({ id, name })}
                  >
                    <Trash2 />
                    นำออก
                  </Button>
                </div>
              </li>
            )
          })}
        </ul>
      )}
      {ids.length < maxImages ? (
        <UploadImage uploading={uploading} onUpload={onUpload} />
      ) : (
        <p className="text-muted-foreground">ครบ {maxImages} ภาพแล้ว นำภาพออกก่อนจึงจะเพิ่มได้</p>
      )}
      <ConfirmDialog
        open={!!removing}
        title={`นำ${removing?.name ?? 'ภาพ'}ออกใช่ไหม`}
        action="ยืนยันนำภาพออก"
        cancel="เก็บภาพไว้"
        onCancel={() => setRemoving(undefined)}
        onConfirm={() => {
          if (!removing) return
          setRemoving(undefined)
          onRemove(removing.id)
        }}
        onClosed={focusSection}
      >
        <p>ภาพจะหายไปทันทีและเรียกคืนไม่ได้ สิ่งที่แก้ไขไว้ในแบบร่างจะถูกบันทึกก่อน</p>
      </ConfirmDialog>
    </>
  )
}

function Picture({
  productId,
  imageId,
  name,
}: {
  productId: string
  imageId: string
  name: string
}) {
  const { data, isPending, isFetching, refetch } = useQuery(imageQuery(productId, imageId))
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
    <div className="grid size-24 shrink-0 place-items-center overflow-clip rounded-thumb border bg-ivory-cream text-center text-sm">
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

function UploadImage({
  uploading,
  onUpload,
}: {
  uploading?: File
  onUpload: (file: File, onDone: () => void) => void
}) {
  const input = useRef<HTMLInputElement>(null)
  const [isConfirmed, setIsConfirmed] = useState(false)
  const [refused, setRefused] = useState('')

  const choose = (file?: File) => {
    if (!file) return
    // Far over the limit, the connection closes before the server's answer can be read.
    const problem =
      file.size === 0 || !['image/jpeg', 'image/png'].includes(file.type)
        ? productErrors.image_invalid
        : file.size > maxSize
          ? productErrors.payload_too_large
          : undefined
    setRefused(problem ?? '')
    // Each image needs a confirmation of its own.
    if (!problem) onUpload(file, () => setIsConfirmed(false))
  }

  return (
    <div className="space-y-2.5">
      {refused && <Alert>{refused}</Alert>}
      <label className="flex items-start gap-2.5">
        <Checkbox
          className="mt-0.5"
          checked={isConfirmed}
          onCheckedChange={(checked) => setIsConfirmed(checked === true)}
        />
        <span>ยืนยันว่าแบรนด์มีสิทธิ์ใช้ภาพที่จะอัปโหลด</span>
      </label>
      <input
        ref={input}
        type="file"
        hidden
        aria-label="เลือกภาพ"
        accept="image/jpeg,image/png"
        onChange={(event) => {
          choose(event.target.files?.[0])
          // The same file can be chosen again after a failure.
          event.target.value = ''
        }}
      />
      <div className="flex flex-wrap items-center gap-x-3 gap-y-1">
        <Button variant="quiet" disabled={!isConfirmed} onClick={() => input.current?.click()}>
          <Upload />
          อัปโหลดภาพ
        </Button>
        {uploading ? (
          <Spinner>กำลังอัปโหลด {uploading.name} อย่าปิดหน้านี้</Spinner>
        ) : (
          <span className="text-sm text-muted-foreground">
            JPEG หรือ PNG ไม่เกิน 10 MB ไม่เกิน {maxImages} ภาพ สิ่งที่แก้ไขไว้จะถูกบันทึกก่อน
          </span>
        )}
      </div>
    </div>
  )
}
