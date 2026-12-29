import { ErrorAlert, LoadState } from '@origin/account'
import { Button, Checkbox, Panel, Status } from '@origin/ui'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { api } from '../../shared/api'
import { formatDay, formatTime } from '../../shared/labels'
import { verificationErrors } from './labels'
import { agreementQuery, type Agreement } from './queries'

export function AgreementPanel({ onAccepted }: { onAccepted: (message: string) => void }) {
  const query = useQuery(agreementQuery)
  const { data } = query
  return (
    <Panel
      title="ข้อตกลงผู้ขาย"
      aside={
        data && (
          <Status tone={data.acceptedAt ? 'ok' : 'wait'}>
            {data.acceptedAt ? 'ยอมรับแล้ว' : 'ยังไม่ได้ยอมรับ'}
          </Status>
        )
      }
    >
      <LoadState query={query} loading="กำลังโหลดข้อตกลง" />
      {data && (
        <>
          <p className="text-muted-foreground">
            ฉบับที่ {data.version} วันที่ {formatDay(data.date)}
            {data.acceptedAt && ` ยอมรับเมื่อ ${formatTime(data.acceptedAt)}`}
          </p>
          {data.isPlaceholder && (
            <p className="rounded-thumb bg-status-wait-bg px-3 py-2 text-status-wait">
              ฉบับนี้เป็นตัวอย่างสำหรับทดสอบระบบ ไม่มีผลทางกฎหมาย
            </p>
          )}
          {data.acceptedAt ? (
            <details>
              <summary className="cursor-pointer underline underline-offset-4">
                อ่านข้อตกลงที่ยอมรับ
              </summary>
              <AgreementText text={data.text} />
            </details>
          ) : (
            <>
              <AgreementText text={data.text} />
              {/* A new version starts with an empty box. */}
              <Accept key={data.fingerprint} agreement={data} onAccepted={onAccepted} />
            </>
          )}
        </>
      )}
    </Panel>
  )
}

const AgreementText = ({ text }: { text: string }) => (
  <div className="mt-2 max-w-3xl whitespace-pre-line wrap-anywhere">{text}</div>
)

function Accept({
  agreement: { version, fingerprint },
  onAccepted,
}: {
  agreement: Agreement
  onAccepted: (message: string) => void
}) {
  const client = useQueryClient()
  const [isTicked, setIsTicked] = useState(false)
  const accept = useMutation({
    mutationFn: () =>
      api.post('/api/v1/brand/agreement/accept', { body: { version, fingerprint } }),
    onSettled: () => client.invalidateQueries({ queryKey: agreementQuery.queryKey }),
    onSuccess: () => onAccepted('ยอมรับข้อตกลงแล้ว'),
  })
  return (
    <form
      className="space-y-3 border-t pt-4"
      onSubmit={(event) => {
        event.preventDefault()
        accept.mutate()
      }}
    >
      <ErrorAlert error={accept.error} texts={verificationErrors} />
      <label className="flex items-start gap-2.5">
        <Checkbox
          className="mt-0.5"
          checked={isTicked}
          onCheckedChange={(checked) => setIsTicked(checked === true)}
        />
        <span>ฉันอ่านข้อตกลงฉบับที่ {version} แล้ว และยอมรับในนามของแบรนด์</span>
      </label>
      <Button type="submit" disabled={!isTicked} loading={accept.isPending}>
        ยอมรับข้อตกลง
      </Button>
    </form>
  )
}
