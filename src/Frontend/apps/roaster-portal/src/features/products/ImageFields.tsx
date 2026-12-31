import { ErrorAlert } from '@origin/account'
import { Button, ConfirmDialog } from '@origin/ui'
import { Trash2 } from 'lucide-react'
import { useState } from 'react'
import { useWatch, type UseFormReturn } from 'react-hook-form'
import { MoveButtons, moveItem, useMoves } from '../../shared/moves'
import { UploadImage } from '../../shared/UploadImage'
import type { DraftValues } from './draft-values'
import { productErrors } from './labels'
import { Picture } from './Picture'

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
  const { list, announcement, move } = useMoves(ids, 'ภาพ', (from, to) =>
    form.setValue('imageIds', moveItem(ids, from, to), { shouldDirty: true }),
  )
  const [removing, setRemoving] = useState<{ id: string; name: string }>()

  return (
    <div ref={list} className="space-y-4">
      <ErrorAlert error={error} texts={productErrors} />
      <p role="status" className="sr-only">
        {announcement}
      </p>
      {ids.length > 0 && (
        <ul aria-label="รูปภาพของสินค้า" className="divide-y">
          {ids.map((id, index) => {
            const name = `ภาพที่ ${index + 1}`
            return (
              <li key={id} className="flex flex-wrap items-center gap-x-4 gap-y-2 py-3 first:pt-0">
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
                  <MoveButtons id={id} name={name} index={index} count={ids.length} move={move} />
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
        <UploadImage
          uploading={uploading}
          note={`ไม่เกิน ${maxImages} ภาพ สิ่งที่แก้ไขไว้จะถูกบันทึกก่อน`}
          onUpload={onUpload}
        />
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
        <p>
          ภาพจะหายจากแบบร่างทันทีและเรียกคืนไม่ได้ ฉบับที่เผยแพร่หรือรอการตรวจสอบยังมีภาพเดิม
          สิ่งที่แก้ไขไว้ในแบบร่างจะถูกบันทึกก่อน
        </p>
      </ConfirmDialog>
    </div>
  )
}
