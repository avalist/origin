import { ErrorAlert, LoadState } from '@origin/account'
import { Button, ConfirmDialog, Facts, PageHeader, Panel, SectionNav, Status } from '@origin/ui'
import { useOpenForm } from '@origin/ui/use-open-form'
import { useIsMutating, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { FilePlus2, Pencil } from 'lucide-react'
import { useRef, useState, type ReactNode } from 'react'
import { api } from '../../shared/api'
import { formatTime } from '../../shared/labels'
import { AgreementPanel } from './AgreementPanel'
import { DetailsFacts } from './DetailsFacts'
import { DetailsForm } from './DetailsForm'
import { DocumentsForm } from './DocumentsForm'
import { EvidenceFiles } from './EvidenceFiles'
import {
  approvalState,
  countMissing,
  documentProblem,
  partNames,
  verificationErrors,
  verificationState,
  type Part,
} from './labels'
import { PublicPreview } from './PublicPreview'
import {
  agreementQuery,
  uploadKey,
  verificationQuery,
  type Submission,
  type Verification,
} from './queries'
import { SubmitPanel } from './SubmitPanel'

const parts: Part[] = ['business', 'premises', 'documents']
const editNames: Record<Part, string> = {
  business: 'แก้ไข',
  premises: 'แก้ไข',
  documents: 'ระบุวันหมดอายุและคำยืนยัน',
}

export function VerificationPage() {
  const query = useQuery(verificationQuery)
  const heading = useRef<HTMLHeadingElement>(null)
  const [notice, setNotice] = useState('')
  // What was asked about may be gone from the screen afterwards, so focus goes to the top of the page.
  const focusTop = () => heading.current?.focus()

  return (
    <div className="space-y-4">
      <title>ยืนยันแบรนด์ | Coffee Collective</title>
      <PageHeader title="ยืนยันแบรนด์" headingRef={heading} notice={notice} />
      <LoadState query={query} loading="กำลังโหลดข้อมูลการยืนยัน" />
      {query.data && (
        <Sections
          verification={query.data}
          onNotice={setNotice}
          onDone={(message) => {
            setNotice(message)
            focusTop()
          }}
          focusTop={focusTop}
        />
      )}
    </div>
  )
}

/** Every part is for reading until it is opened, and one form is open at a time. */
function Sections({
  verification,
  onNotice,
  onDone,
  focusTop,
}: {
  verification: Verification
  onNotice: (message: string) => void
  onDone: (message: string) => void
  focusTop: () => void
}) {
  const { inProgress, checklist } = verification
  const draft = inProgress?.status === 'draft' ? inProgress : undefined
  const agreement = useQuery(agreementQuery)
  const headings = useRef<Partial<Record<Part, HTMLHeadingElement | null>>>({})
  const focusPart = (part: Part) => headings.current[part]?.focus()
  const form = useOpenForm(focusPart)
  const editing = draft && form.editing
  const isUploading = useIsMutating({ mutationKey: uploadKey }) > 0
  const saved = (message: string) => {
    form.close()
    onDone(message)
  }

  const summary = (submission: Submission, part: Part) => {
    const missing =
      part === 'documents'
        ? checklist.items.filter((item) => documentProblem(item, submission)).length
        : countMissing(submission.details, part)
    return missing > 0 ? `ยังขาด ${missing} รายการ` : 'ครบแล้ว'
  }
  const nav = [
    { id: 'status', name: 'สถานะ', summary: verificationState(verification).name },
    {
      id: 'agreement',
      name: '1. ข้อตกลงผู้ขาย',
      summary: agreement.data ? (agreement.data.acceptedAt ? 'ยอมรับแล้ว' : 'ยังไม่ได้ยอมรับ') : '',
    },
    ...(inProgress
      ? parts.map((part, index) => ({
          id: part,
          name: `${index + 2}. ${partNames[part]}`,
          summary: summary(inProgress, part),
          isUnsaved: form.isUnsaved && editing === part,
        }))
      : []),
    ...(draft ? [{ id: 'submit', name: '5. ตรวจสอบและส่ง', summary: 'ขั้นตอนสุดท้าย' }] : []),
    { id: 'preview', name: 'ตัวอย่างสาธารณะ', summary: 'สิ่งที่ผู้บริโภคเห็น' },
  ]

  const body = (submission: Submission, part: Part) => {
    const formProps = {
      onUnsaved: form.setIsUnsaved,
      onSaved: saved,
      onCancel: () => form.open(),
    }
    if (part === 'documents')
      return editing === part ? (
        <DocumentsForm draft={submission} checklist={checklist} {...formProps} />
      ) : (
        <EvidenceFiles
          submission={submission}
          checklist={checklist}
          onDone={onNotice}
          focusPart={() => focusPart(part)}
        />
      )
    return editing === part ? (
      <DetailsForm draft={submission} part={part} {...formProps} />
    ) : (
      <DetailsFacts details={submission.details} part={part} />
    )
  }

  return (
    <div className="grid items-start gap-4 xl:grid-cols-[13rem_minmax(0,60rem)]">
      <SectionNav parts={nav} />
      <div className="min-w-0 space-y-4">
        <Section id="status">
          <StatusPanel verification={verification} onStarted={onDone} />
        </Section>
        <Section id="agreement">
          <AgreementPanel onAccepted={onDone} />
        </Section>
        {inProgress &&
          parts.map((part) => (
            <Section key={part} id={part}>
              <Panel
                flush
                title={partNames[part]}
                headingRef={(element) => {
                  headings.current[part] = element
                }}
                aside={
                  draft &&
                  editing !== part && (
                    <Button
                      variant="quiet"
                      size="small"
                      aria-label={`${editNames[part]} – ${partNames[part]}`}
                      // The form takes the place of the files, which show how an upload goes and ends.
                      disabled={part === 'documents' && isUploading}
                      onClick={() => {
                        onNotice('')
                        form.open(part)
                      }}
                    >
                      <Pencil />
                      {editNames[part]}
                    </Button>
                  )
                }
              >
                {body(inProgress, part)}
              </Panel>
            </Section>
          ))}
        {draft && (
          <Section id="submit">
            <SubmitPanel
              draft={draft}
              onAsk={(then) => {
                onNotice('')
                form.leave(then)
              }}
              onSubmitted={onDone}
              focusTop={focusTop}
            />
          </Section>
        )}
        <Section id="preview">
          <PublicPreview />
        </Section>
      </div>
      <ConfirmDialog {...form.discard}>
        <p>สิ่งที่กรอกใน{form.editing ? partNames[form.editing] : 'หมวดนี้'}จะหายไป</p>
      </ConfirmDialog>
    </div>
  )
}

const Section = ({ id, children }: { id: string; children: ReactNode }) => (
  <div id={id} className="scroll-mt-5">
    {children}
  </div>
)

function StatusPanel({
  verification,
  onStarted,
}: {
  verification: Verification
  onStarted: (message: string) => void
}) {
  const client = useQueryClient()
  const { approval, inProgress, latestDecision } = verification
  const { name, tone, next } = verificationState(verification)
  const isFirst = !approval && !latestDecision
  const start = useMutation({
    mutationFn: () => api.post('/api/v1/brand/verification/draft'),
    onSettled: () => client.invalidateQueries({ queryKey: verificationQuery.queryKey }),
    onSuccess: () => onStarted('เริ่มแบบร่างแล้ว กรอกข้อมูลทีละหมวดได้'),
  })

  const facts: [string, ReactNode][] = [['ขั้นตอนต่อไป', next]]
  if (inProgress)
    facts.push([
      'ฉบับ',
      `ฉบับที่ ${inProgress.number}${inProgress.submittedAt ? ` ส่งเมื่อ ${formatTime(inProgress.submittedAt)}` : ''}`,
    ])
  if (latestDecision?.reason)
    facts.push([
      'เหตุผลจากผู้ตรวจ',
      <Reason
        key="reason"
        text={latestDecision.reason}
        about={`ฉบับที่ ${latestDecision.number} ตรวจเมื่อ ${formatTime(latestDecision.decidedAt)}`}
      />,
    ])
  if (approval) {
    const state = approvalState(approval.status)
    facts.push([
      'ผลอนุมัติ',
      <span key="approval" className="flex flex-wrap items-center gap-x-3 gap-y-1">
        <Status tone={state.tone}>{state.name}</Status>
        ฉบับที่ {approval.number}{' '}
        {approval.endedAt
          ? `สิ้นสุดเมื่อ ${formatTime(approval.endedAt)}`
          : `ใช้ได้ถึง ${formatTime(approval.validUntil)}`}
      </span>,
    ])
    if (approval.endReason)
      facts.push(['เหตุผลที่สิ้นสุด', <Reason key="end" text={approval.endReason} />])
  }

  return (
    <Panel flush title="สถานะ" aside={<Status tone={tone}>{name}</Status>}>
      {start.error && (
        <div className="px-4 pb-3">
          <ErrorAlert error={start.error} texts={verificationErrors} />
        </div>
      )}
      <Facts items={facts} />
      {!inProgress && (
        <div className="px-4 pb-4">
          <Button loading={start.isPending} onClick={() => start.mutate()}>
            <FilePlus2 />
            {isFirst ? 'เริ่มกรอกข้อมูล' : 'เริ่มฉบับใหม่จากข้อมูลเดิม'}
          </Button>
        </div>
      )}
    </Panel>
  )
}

const Reason = ({ text, about }: { text: string; about?: string }) => (
  <>
    <span className="whitespace-pre-line">{text}</span>
    {about && <span className="block text-sm text-muted-foreground">{about}</span>}
  </>
)
