import { ErrorAlert } from '@origin/account'
import { Button, Panel } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Copy, Send } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { api } from '../../shared/api'
import { channelTypeName, formatTime } from '../../shared/labels'
import { channelErrors } from './labels'
import { channelsQuery, type Channel } from './queries'

/** The code of the check in progress, what to do with it, and the request for the check. */
export function ChannelCode({
  channel: { id, type, address, check },
  onSubmitted,
  onFailed,
  onClose,
}: {
  channel: Channel
  onSubmitted: (message: string) => void
  onFailed: (error: Error) => void
  onClose: () => void
}) {
  const client = useQueryClient()
  const heading = useRef<HTMLHeadingElement>(null)
  const [copied, setCopied] = useState('')
  useEffect(() => heading.current?.focus(), [])
  const submit = useMutation({
    mutationFn: () => api.post('/api/v1/brand/channels/{id}/checks/submit', { path: { id } }),
    onSettled: () => client.invalidateQueries({ queryKey: channelsQuery.queryKey }),
    onError: onFailed,
    onSuccess: () => onSubmitted(`ขอให้ตรวจ ${channelTypeName(type)} แล้ว`),
  })
  const copy = async (code: string) => {
    try {
      await navigator.clipboard.writeText(code)
      setCopied('คัดลอกรหัสแล้ว')
    } catch {
      setCopied('คัดลอกไม่ได้ เลือกรหัสแล้วคัดลอกเอง')
    }
  }

  return (
    <Panel title={`รหัสของ ${channelTypeName(type)}`} headingRef={heading}>
      <ErrorAlert error={submit.error} texts={channelErrors} />
      <p className="text-sm wrap-anywhere text-muted-foreground">{address}</p>
      {check?.code ? (
        <>
          <div className="flex flex-wrap items-center gap-3">
            <code className="text-lg font-semibold select-all">{check.code}</code>
            <Button variant="quiet" size="small" onClick={() => void copy(check.code!)}>
              <Copy />
              คัดลอกรหัส
            </Button>
            <span role="status" className="text-sm text-muted-foreground">
              {copied}
            </span>
          </div>
          {check.status === 'open' ? (
            <>
              <ol className="list-decimal space-y-1 pl-5">
                <li>วางรหัสนี้ในหน้าหรือโปรไฟล์ตามที่อยู่ข้างบน ให้คนทั่วไปเห็นได้</li>
                <li>กดขอให้ตรวจ แล้วคงรหัสไว้จนกว่าจะมีผล</li>
              </ol>
              <Button loading={submit.isPending} onClick={() => submit.mutate()}>
                <Send />
                วางรหัสแล้ว ขอให้ตรวจ
              </Button>
            </>
          ) : (
            <p>
              {check.submittedAt && `ขอให้ตรวจเมื่อ ${formatTime(check.submittedAt)} `}
              คงรหัสไว้ในหน้านั้นจนกว่าจะมีผล
            </p>
          )}
        </>
      ) : (
        <p>รหัสนี้ใช้ไม่ได้แล้ว ดูสถานะล่าสุดในตาราง</p>
      )}
      <div>
        <Button variant="quiet" onClick={onClose}>
          ปิด
        </Button>
      </div>
    </Panel>
  )
}
