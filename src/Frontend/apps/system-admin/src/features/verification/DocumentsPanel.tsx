import { ErrorAlert } from '@origin/account'
import { Button, Facts, saveFile, Status, Table } from '@origin/ui'
import { useMutation } from '@tanstack/react-query'
import { Download } from 'lucide-react'
import type { ReactNode } from 'react'
import { api } from '../../shared/api'
import { Changed } from '../../shared/Changed'
import { formatDay, formatTime, today } from '../../shared/time'
import { documentName, fileTypeName, reviewErrors } from './labels'
import type { EvidenceDocument, Submission } from './queries'

const permitText = ({ noFoodPermitReason }: Submission) => noFoodPermitReason ?? 'ไม่ได้ระบุ'

/** The files of one version, and what the owner declared instead of a file. */
export function Documents({
  brandId,
  submission,
  approved,
}: {
  brandId: string
  submission: Submission
  approved?: Submission
}) {
  const { documents } = submission
  const download = useMutation({
    mutationFn: (fileId: string) =>
      api.download('/api/v1/admin/brands/{id}/verification/files/{fileId}', {
        path: { id: brandId, fileId },
      }),
    onSuccess: saveFile,
  })
  const removed = approved?.documents.filter(
    (old) => !documents.some(({ fileId }) => fileId === old.fileId),
  )
  const permit = permitText(submission)
  const permitBefore = approved && permitText(approved)
  const declared: [string, ReactNode][] = [
    [
      'เหตุผลที่ไม่ต้องมีใบอนุญาต',
      permitBefore !== undefined && permitBefore !== permit ? (
        <Changed key="permit" before={permitBefore}>
          <span className="whitespace-pre-line">{permit}</span>
        </Changed>
      ) : (
        <span key="permit" className="whitespace-pre-line">
          {permit}
        </span>
      ),
    ],
    [
      'สิทธิ์ในเนื้อหา',
      submission.contentRightsConfirmed ? 'ยืนยันว่ามีสิทธิ์ใช้ชื่อ โลโก้ และภาพ' : 'ไม่ได้ยืนยันสิทธิ์',
    ],
  ]
  if (removed?.length)
    declared.push([
      'ไฟล์ที่นำออก',
      `${removed.map(({ type }) => documentName(type)).join(' · ')} (มีในฉบับที่อนุมัติไว้)`,
    ])

  return (
    <>
      <p className="px-4 pb-3 text-sm text-muted-foreground">
        ไฟล์มาจากแบรนด์และยังไม่ได้สแกนมัลแวร์ ระบบบันทึกทุกครั้งที่ดาวน์โหลด
      </p>
      {download.error && (
        <div className="px-4 pb-3">
          <ErrorAlert error={download.error} texts={reviewErrors} />
        </div>
      )}
      {documents.length > 0 ? (
        <Table label="เอกสาร" columns={['เอกสาร', 'วันหมดอายุ', '']}>
          <Table.Body>
            {documents.map((file) => {
              const same = documents.filter(({ type }) => type === file.type)
              return (
                <FileRow
                  key={file.fileId}
                  file={file}
                  name={
                    documentName(file.type) +
                    (same.length > 1 ? ` ไฟล์ที่ ${same.indexOf(file) + 1}` : '')
                  }
                  approved={approved}
                  isDownloading={download.isPending && download.variables === file.fileId}
                  onDownload={() => download.mutate(file.fileId)}
                />
              )
            })}
          </Table.Body>
        </Table>
      ) : (
        <p className="px-4 pb-3">ไม่มีไฟล์</p>
      )}
      <div className="border-t pt-3">
        <Facts items={declared} />
      </div>
    </>
  )
}

const expiryText = ({ expiresOn, neverExpires }: EvidenceDocument) =>
  expiresOn ? formatDay(expiresOn) : neverExpires ? 'ไม่มีวันหมดอายุ' : 'ไม่ได้ระบุ'

function FileRow({
  file,
  name,
  approved,
  isDownloading,
  onDownload,
}: {
  file: EvidenceDocument
  /** Tells the files apart. */
  name: string
  approved?: Submission
  isDownloading: boolean
  onDownload: () => void
}) {
  const { fileId, contentType, addedAt, expiresOn } = file
  const old = approved?.documents.find((document) => document.fileId === fileId)
  const expiry = expiryText(file)
  return (
    <Table.Row>
      <Table.Head>
        <span className="flex flex-wrap items-center gap-x-3 gap-y-1">
          {name}
          {approved && !old && <Status tone="wait">ไฟล์ใหม่</Status>}
        </span>
        <span className="block text-sm font-normal text-muted-foreground">
          {fileTypeName(contentType)} เพิ่มเมื่อ {formatTime(addedAt)}
        </span>
      </Table.Head>
      <Table.Cell>
        {old && expiryText(old) !== expiry ? (
          <Changed before={expiryText(old)}>{expiry}</Changed>
        ) : (
          expiry
        )}
        {expiresOn && expiresOn < today() && (
          <span className="block">
            <Status tone="stop">หมดอายุแล้ว</Status>
          </span>
        )}
      </Table.Cell>
      <Table.Cell className="text-right">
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
      </Table.Cell>
    </Table.Row>
  )
}
