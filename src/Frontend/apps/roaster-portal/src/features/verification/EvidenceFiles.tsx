import { ErrorAlert } from '@origin/account'
import { Alert, Button, ConfirmDialog, saveFile, Spinner, Status } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Download, Trash2, Upload } from 'lucide-react'
import { useRef, useState } from 'react'
import { api } from '../../shared/api'
import { formatDay, formatTime, today } from '../../shared/labels'
import { documentHints, documentName, documentProblem, verificationErrors } from './labels'
import {
  uploadKey,
  verificationQuery,
  type EvidenceDocument,
  type Submission,
  type Verification,
} from './queries'

const maxSize = 10 * 1024 * 1024
const typeNames: Record<string, string> = {
  'application/pdf': 'PDF',
  'image/jpeg': 'JPEG',
  'image/png': 'PNG',
}

const sizeText = (bytes: number) =>
  bytes < 1024 * 1024
    ? `${Math.max(1, Math.round(bytes / 1024))} KB`
    : `${(bytes / 1024 / 1024).toFixed(1)} MB`

/** The files of a submission by kind. They can be added and removed while it is a draft. */
export function EvidenceFiles({
  submission,
  checklist,
  onDone,
  focusPart,
}: {
  submission: Submission
  checklist: Verification['checklist']
  onDone: (message: string) => void
  focusPart: () => void
}) {
  const client = useQueryClient()
  const [removing, setRemoving] = useState<EvidenceDocument>()
  const isDraft = submission.status === 'draft'
  const remove = useMutation({
    mutationFn: ({ fileId }: EvidenceDocument) =>
      api.delete('/api/v1/brand/verification/draft/files/{id}', { path: { id: fileId } }),
    onSettled: () => client.invalidateQueries({ queryKey: verificationQuery.queryKey }),
    onSuccess: (_, { type }) => {
      setRemoving(undefined)
      onDone(`นำไฟล์ออกจาก${documentName(type)}แล้ว`)
    },
  })
  const download = useMutation({
    mutationFn: ({ fileId }: EvidenceDocument) =>
      api.download('/api/v1/brand/verification/files/{id}', { path: { id: fileId } }),
    onSuccess: saveFile,
  })

  return (
    <>
      {download.error && (
        <div className="px-4 pb-3">
          <ErrorAlert error={download.error} texts={verificationErrors} />
        </div>
      )}
      <ul>
        {checklist.items.map((item) => {
          const { type, rule } = item
          const files = submission.documents.filter((document) => document.type === type)
          const problem = documentProblem(item, submission)
          return (
            <li key={type} className="space-y-2.5 border-t px-4 py-3.5">
              <div className="flex flex-wrap items-center gap-x-3 gap-y-1">
                <h3 className="font-semibold">{documentName(type)}</h3>
                <Status tone={problem ? 'wait' : 'ok'}>{problem ?? 'ครบแล้ว'}</Status>
              </div>
              <p className="max-w-2xl text-sm text-muted-foreground">{documentHints[type]}</p>
              {files.length > 0 && (
                <ul aria-label={`ไฟล์ของ${documentName(type)}`} className="divide-y">
                  {files.map((file, index) => (
                    <FileRow
                      key={file.fileId}
                      file={file}
                      name={`${documentName(type)} ไฟล์ที่ ${index + 1}`}
                      isDownloading={
                        download.isPending && download.variables.fileId === file.fileId
                      }
                      onDownload={() => download.mutate(file)}
                      onRemove={
                        isDraft
                          ? () => {
                              remove.reset()
                              setRemoving(file)
                            }
                          : undefined
                      }
                    />
                  ))}
                </ul>
              )}
              {rule === 'required_or_reason' && submission.noFoodPermitReason && (
                <p className="wrap-anywhere whitespace-pre-line">
                  เหตุผลที่ไม่ต้องมีใบอนุญาต: {submission.noFoodPermitReason}
                </p>
              )}
              {rule === 'confirmation' && submission.contentRightsConfirmed && (
                <p>ยืนยันแล้วว่าแบรนด์มีสิทธิ์ใช้ชื่อ โลโก้ และภาพ</p>
              )}
              {isDraft && <UploadFile type={type} />}
            </li>
          )
        })}
      </ul>
      <ConfirmDialog
        open={!!removing}
        title={`นำไฟล์ออกจาก${documentName(removing?.type ?? '')}ใช่ไหม`}
        action="ยืนยันนำไฟล์ออก"
        cancel="เก็บไฟล์ไว้"
        loading={remove.isPending}
        onCancel={() => {
          remove.reset()
          setRemoving(undefined)
        }}
        onConfirm={() => removing && remove.mutate(removing)}
        onClosed={focusPart}
      >
        <ErrorAlert error={remove.error} texts={verificationErrors} />
        <p>ไฟล์จะหายไปจากแบบร่างนี้ หากต้องการใช้อีกต้องอัปโหลดใหม่</p>
      </ConfirmDialog>
    </>
  )
}

function FileRow({
  file: { contentType, size, state, expiresOn, neverExpires, addedAt },
  name,
  isDownloading,
  onDownload,
  onRemove,
}: {
  file: EvidenceDocument
  /** Tells the buttons of the files apart. */
  name: string
  isDownloading: boolean
  onDownload: () => void
  onRemove?: () => void
}) {
  const isStored = state === 'stored'
  const isExpired = !!expiresOn && expiresOn < today()
  return (
    <li className="flex flex-wrap items-center justify-between gap-x-4 gap-y-2 py-2">
      <div className="min-w-0">
        <p>
          {typeNames[contentType] ?? contentType} {sizeText(size)}
          <span className="text-muted-foreground"> เพิ่มเมื่อ {formatTime(addedAt)}</span>
        </p>
        <p
          className={`text-sm ${isStored && !isExpired ? 'text-muted-foreground' : 'font-medium text-status-stop'}`}
        >
          {!isStored
            ? 'ยังอัปโหลดไม่เสร็จ หากค้างอยู่นาน ให้นำออกแล้วอัปโหลดใหม่'
            : expiresOn
              ? `${isExpired ? 'หมดอายุแล้วเมื่อ' : 'ใช้ได้ถึง'} ${formatDay(expiresOn)}`
              : neverExpires
                ? 'ไม่มีวันหมดอายุ'
                : 'ยังไม่ได้ระบุวันหมดอายุ'}
        </p>
      </div>
      <div className="flex flex-wrap gap-2">
        {isStored && (
          <Button
            variant="quiet"
            size="small"
            aria-label={`ดาวน์โหลด – ${name}`}
            loading={isDownloading}
            onClick={onDownload}
          >
            <Download />
            ดาวน์โหลด
          </Button>
        )}
        {onRemove && (
          <Button variant="quiet" size="small" aria-label={`นำออก – ${name}`} onClick={onRemove}>
            <Trash2 />
            นำออก
          </Button>
        )}
      </div>
    </li>
  )
}

function UploadFile({ type }: { type: string }) {
  const client = useQueryClient()
  const input = useRef<HTMLInputElement>(null)
  const [refused, setRefused] = useState('')
  const upload = useMutation({
    mutationKey: uploadKey,
    mutationFn: (file: File) =>
      api.upload('/api/v1/brand/verification/draft/files', { query: { type }, file }),
    // An upload that failed can leave an unfinished file, which the owner has to see.
    onSettled: () => client.invalidateQueries({ queryKey: verificationQuery.queryKey }),
  })
  const name = documentName(type)

  const choose = (file?: File) => {
    if (!file) return
    upload.reset()
    // Far over the limit, the connection closes before the server's answer can be read.
    const problem =
      file.size === 0
        ? verificationErrors.file_empty
        : file.size > maxSize
          ? verificationErrors.payload_too_large
          : undefined
    setRefused(problem ?? '')
    if (!problem) upload.mutate(file)
  }

  return (
    <div className="space-y-2.5">
      {refused && <Alert>{refused}</Alert>}
      <ErrorAlert error={upload.error} texts={verificationErrors} />
      <input
        ref={input}
        type="file"
        hidden
        aria-label={`เลือกไฟล์ – ${name}`}
        accept="application/pdf,image/jpeg,image/png"
        onChange={(event) => {
          choose(event.target.files?.[0])
          // The same file can be chosen again after a failure.
          event.target.value = ''
        }}
      />
      <div className="flex flex-wrap items-center gap-x-3 gap-y-1">
        <Button
          variant="quiet"
          size="small"
          aria-label={`อัปโหลดไฟล์ – ${name}`}
          disabled={upload.isPending}
          onClick={() => input.current?.click()}
        >
          <Upload />
          อัปโหลดไฟล์
        </Button>
        {upload.isPending ? (
          <Spinner>
            กำลังอัปโหลด {upload.variables.name} ({sizeText(upload.variables.size)}) อย่าปิดหน้านี้
          </Spinner>
        ) : (
          <span className="text-sm text-muted-foreground">PDF, JPEG หรือ PNG ไม่เกิน 10 MB</span>
        )}
      </div>
    </div>
  )
}
