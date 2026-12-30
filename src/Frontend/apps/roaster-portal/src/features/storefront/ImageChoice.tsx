import { LoadState } from '@origin/account'
import { Button, FieldError } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { ImagePlus, X } from 'lucide-react'
import { useId, useRef, useState } from 'react'
import { storefrontErrors } from './labels'
import { libraryQuery, type LibraryImage } from './queries'
import { StorefrontImage } from './StorefrontImage'

/** An image has no name of its own, so it is known by its place in the library. */
export const imageName = (images: readonly LibraryImage[] | undefined, imageId: string) => {
  if (!images) return 'ภาพที่เลือก'
  const index = images.findIndex(({ id }) => id === imageId)
  return index < 0 ? 'ภาพที่ไม่อยู่ในคลังแล้ว' : `ภาพที่ ${index + 1}`
}

/** One optional image from the library. */
export function ImageChoice({
  label,
  value,
  error,
  onChange,
}: {
  label: string
  /** Empty without an image. */
  value: string
  error?: string
  onChange: (imageId: string) => void
}) {
  const errorId = useId()
  const { data } = useQuery(libraryQuery)
  const name = imageName(data?.images, value)
  return (
    <fieldset
      className="min-w-0 space-y-2"
      data-invalid={error ? true : undefined}
      aria-describedby={error ? errorId : undefined}
    >
      <legend className="mb-2 font-medium">{label}</legend>
      <div className="flex flex-wrap items-center gap-3">
        {value ? (
          <>
            <StorefrontImage key={value} imageId={value} name="" />
            <span>{name}</span>
          </>
        ) : (
          <span className="text-muted-foreground">ยังไม่ได้เลือกภาพ</span>
        )}
      </div>
      <ImagePicker
        action={value ? 'เปลี่ยนภาพ' : 'เลือกภาพ'}
        context={label}
        used={value ? [value] : []}
        onPick={onChange}
        onClear={value ? () => onChange('') : undefined}
      />
      {error && <FieldError id={errorId}>{error}</FieldError>}
    </fieldset>
  )
}

/** Opens the library below its button. */
export function ImagePicker({
  action,
  context,
  used,
  onPick,
  onClear,
}: {
  action: string
  /** What the image is for, for screen readers. */
  context: string
  /** Images that cannot be picked again. */
  used: readonly string[]
  onPick: (imageId: string) => void
  onClear?: () => void
}) {
  const id = useId()
  const button = useRef<HTMLButtonElement>(null)
  const [isOpen, setIsOpen] = useState(false)
  const library = useQuery(libraryQuery)
  const images = library.data?.images
  const choices = images?.filter((image) => !used.includes(image.id))
  const done = () => {
    setIsOpen(false)
    button.current?.focus()
  }

  return (
    <div className="space-y-3">
      <div className="flex flex-wrap gap-2">
        <Button
          ref={button}
          variant="quiet"
          size="small"
          aria-label={`${action} – ${context}`}
          aria-expanded={isOpen}
          aria-controls={isOpen ? id : undefined}
          onClick={() => setIsOpen(!isOpen)}
        >
          <ImagePlus />
          {action}
        </Button>
        {onClear && (
          <Button
            variant="quiet"
            size="small"
            aria-label={`ไม่ใช้ภาพ – ${context}`}
            onClick={() => {
              onClear()
              done()
            }}
          >
            <X />
            ไม่ใช้ภาพ
          </Button>
        )}
      </div>
      {isOpen && (
        <div id={id} className="rounded-thumb border p-3">
          <LoadState query={library} loading="กำลังโหลดคลังภาพ" texts={storefrontErrors} />
          {choices?.length === 0 && (
            <p className="text-muted-foreground">
              {images?.length ? 'ไม่มีภาพอื่นในคลัง' : 'คลังยังไม่มีภาพ'} อัปโหลดได้ที่หัวข้อคลังภาพ
            </p>
          )}
          {!!choices?.length && (
            <ul aria-label="ภาพในคลัง" className="flex flex-wrap gap-2">
              {choices.map((image) => {
                const name = imageName(images, image.id)
                return (
                  <li key={image.id} className="w-24 space-y-1 text-center">
                    <StorefrontImage imageId={image.id} name="" />
                    <Button
                      variant="quiet"
                      size="small"
                      className="w-full px-1"
                      aria-label={`เลือก${name} – ${context}`}
                      onClick={() => {
                        onPick(image.id)
                        done()
                      }}
                    >
                      {name}
                    </Button>
                  </li>
                )
              })}
            </ul>
          )}
        </div>
      )}
    </div>
  )
}
