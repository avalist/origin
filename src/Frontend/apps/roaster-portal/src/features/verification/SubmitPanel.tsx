import { ErrorAlert } from '@origin/account'
import { ProblemDetailsError } from '@origin/api-client'
import { Button, ConfirmDialog, Panel } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Send } from 'lucide-react'
import { useRef, useState } from 'react'
import { api } from '../../shared/api'
import { describeProblem, verificationErrors } from './labels'
import { agreementQuery, verificationQuery, type Submission } from './queries'

const hasCode = (error: Error | null, code: string) =>
  error instanceof ProblemDetailsError && error.code === code

/** The last step of a draft. The server checks everything and names each part that is missing. */
export function SubmitPanel({
  draft,
  onAsk,
  onSubmitted,
  focusTop,
}: {
  draft: Submission
  /** Asks about a form that is still open, and then goes on. */
  onAsk: (then: () => void) => void
  onSubmitted: (message: string) => void
  focusTop: () => void
}) {
  const client = useQueryClient()
  const heading = useRef<HTMLHeadingElement>(null)
  const [isAsking, setIsAsking] = useState(false)
  const submit = useMutation({
    mutationFn: ({ version }: Submission) =>
      api.post('/api/v1/brand/verification/draft/submit', { body: { version } }),
    onSuccess: () => onSubmitted('ส่งข้อมูลให้ตรวจสอบแล้ว'),
    onSettled: async () => {
      await Promise.all([
        client.invalidateQueries({ queryKey: verificationQuery.queryKey }),
        client.invalidateQueries({ queryKey: agreementQuery.queryKey }),
      ])
      setIsAsking(false)
    },
  })
  const { error } = submit
  const isIncomplete = hasCode(error, 'submission_incomplete')
  // A list of missing parts is out of date once something in the draft has changed.
  const isOutdated = isIncomplete && JSON.stringify(submit.variables) !== JSON.stringify(draft)

  return (
    <Panel title="ตรวจสอบและส่ง" headingRef={heading}>
      {!isOutdated && <ErrorAlert error={error} texts={verificationErrors} />}
      {isIncomplete && !isOutdated && error instanceof ProblemDetailsError && (
        <ul aria-label="สิ่งที่ต้องแก้ไข" className="list-disc space-y-1 pl-5">
          {Object.entries(error.fieldErrors).flatMap(([path, problems]) =>
            problems.map(({ code }) => {
              const { part, text } = describeProblem(path, code)
              return (
                <li key={`${path} ${code}`}>
                  <a href={`#${part}`} className="underline underline-offset-4">
                    {text}
                  </a>
                </li>
              )
            }),
          )}
        </ul>
      )}
      <p>ตรวจข้อมูลทุกหมวดก่อนส่ง หลังส่งแล้วจะแก้ไขฉบับนี้ไม่ได้ จนกว่าผู้ดูแลระบบจะแจ้งผล</p>
      <Button
        onClick={() =>
          onAsk(() => {
            submit.reset()
            setIsAsking(true)
          })
        }
      >
        <Send />
        ส่งให้ตรวจสอบ
      </Button>
      <ConfirmDialog
        open={isAsking}
        title={`ส่งฉบับที่ ${draft.number} ให้ตรวจสอบใช่ไหม`}
        action="ยืนยันส่ง"
        cancel="กลับไปตรวจข้อมูล"
        loading={submit.isPending}
        onCancel={() => setIsAsking(false)}
        onConfirm={() => submit.mutate(draft)}
        onClosed={() => {
          // A submitted draft takes this part off the page.
          if (heading.current) heading.current.focus()
          else focusTop()
        }}
      >
        <p>ผู้ดูแลระบบจะเห็นข้อมูลและเอกสารทั้งหมดในฉบับนี้ และคุณจะแก้ไขไม่ได้ระหว่างรอผล</p>
      </ConfirmDialog>
    </Panel>
  )
}
