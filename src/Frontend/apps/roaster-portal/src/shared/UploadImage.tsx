import { Alert, Button, Checkbox, Spinner } from '@origin/ui'
import { Upload } from 'lucide-react'
import { useRef, useState } from 'react'
import { imageErrors } from './labels'

const maxSize = 10 * 1024 * 1024

/** Uploads one image after the person confirms the right to use it. */
export function UploadImage({
  uploading,
  note,
  onUpload,
}: {
  uploading?: File
  /** What else to know before uploading, after the types and the size. */
  note: string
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
        ? imageErrors.image_invalid
        : file.size > maxSize
          ? imageErrors.payload_too_large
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
          disabled={!!uploading}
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
        <Button
          variant="quiet"
          disabled={!isConfirmed || !!uploading}
          onClick={() => input.current?.click()}
        >
          <Upload />
          อัปโหลดภาพ
        </Button>
        {uploading ? (
          <Spinner>กำลังอัปโหลด {uploading.name} อย่าปิดหน้านี้</Spinner>
        ) : (
          <span className="text-sm text-muted-foreground">JPEG หรือ PNG ไม่เกิน 10 MB {note}</span>
        )}
      </div>
    </div>
  )
}
