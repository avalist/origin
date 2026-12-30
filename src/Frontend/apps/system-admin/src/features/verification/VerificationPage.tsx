import { LoadState } from '@origin/account'
import { Button, ConfirmDialog, PageHeader, Panel, SectionNav, Status } from '@origin/ui'
import { useOpenForm } from '@origin/ui/use-open-form'
import { useQuery } from '@tanstack/react-query'
import { useEffect, useRef, useState, type ReactNode, type Ref } from 'react'
import { Link, useSearchParams } from 'react-router'
import { api } from '../../shared/api'
import type { FormProps } from '../../shared/ReviewForm'
import { formatTime } from '../../shared/time'
import { channelName, ChannelsTable, type ChannelAction } from './ChannelsTable'
import { DecisionForm } from './DecisionForm'
import { Documents } from './DocumentsPanel'
import { DecisionText, HistoryTable } from './HistoryTable'
import { approvalState, comparedWith, lastApproved, submissionState, waitingIn } from './labels'
import { PublicPreview } from './PublicPreview'
import { verificationQuery, type Channel, type Submission, type Verification } from './queries'
import { ReasonForm } from './ReasonForm'
import { StatusFacts } from './StatusFacts'
import { SubmissionDetails } from './SubmissionDetails'
import { VerifyChannelForm } from './VerifyChannelForm'

/** A form keeps what the operator saw when opening it, also when that has changed or gone since. */
type OpenForm =
  | { kind: 'decide'; submission: Submission }
  | { kind: 'withdraw' }
  | { kind: ChannelAction; channel: Channel }

export function VerificationPage({ brandId, brandName }: { brandId: string; brandName: string }) {
  const query = useQuery(verificationQuery(brandId))
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])
  const [notice, setNotice] = useState('')
  const title = `ตรวจสอบ ${brandName}`

  return (
    <div className="space-y-4">
      <title>{`${title} | Coffee Collective`}</title>
      <PageHeader
        title={title}
        headingRef={heading}
        notice={notice}
        back={
          <Link to={`/brands/${brandId}`} className="underline underline-offset-4">
            ข้อมูลแบรนด์
          </Link>
        }
        actions={
          <Link to="/reviews" className="underline underline-offset-4">
            รายการรอตรวจสอบทั้งหมด
          </Link>
        }
      />
      <LoadState query={query} loading="กำลังโหลดข้อมูลการยืนยัน" />
      {query.data && (
        <Sections
          brandId={brandId}
          verification={query.data}
          onNotice={setNotice}
          focusTop={() => heading.current?.focus()}
        />
      )}
    </div>
  )
}

/** Everything is for reading until a decision is opened, and one form is open at a time. */
function Sections({
  brandId,
  verification,
  onNotice,
  focusTop,
}: {
  brandId: string
  verification: Verification
  onNotice: (message: string) => void
  focusTop: () => void
}) {
  const { submissions, channels, approvedNumber } = verification
  const [params, setParams] = useSearchParams()
  const statusHeading = useRef<HTMLHeadingElement>(null)
  const submissionHeading = useRef<HTMLHeadingElement>(null)
  const decisionHeading = useRef<HTMLHeadingElement>(null)
  const channelsHeading = useRef<HTMLHeadingElement>(null)

  const form = useOpenForm<OpenForm>(({ kind }) => {
    const heading =
      kind === 'decide' ? decisionHeading : kind === 'withdraw' ? statusHeading : channelsHeading
    heading.current?.focus()
  })
  const { editing } = form
  const open = (next: OpenForm) => {
    onNotice('')
    form.open(next)
  }
  const formProps: FormProps = {
    brandId,
    onUnsaved: form.setIsUnsaved,
    onSaved: (message) => {
      form.close()
      onNotice(message)
      focusTop()
    },
    onCancel: () => form.open(),
    focusTop,
  }

  const latest = submissions[0]
  const wanted = params.get('version')
  // A form for a decision stays with its version, also when the owner sends a newer one meanwhile.
  const shownId = editing?.kind === 'decide' ? editing.submission.id : undefined
  const shown =
    submissions.find(({ id, number }) => (shownId ? id === shownId : `${number}` === wanted)) ??
    latest
  const show = (submission: Submission) =>
    form.leave(() => {
      onNotice('')
      setParams(submission === latest ? {} : { version: `${submission.number}` }, { replace: true })
      submissionHeading.current?.focus()
    })

  const approval = lastApproved(verification)?.approval
  const waiting = waitingIn(verification)
  const nav = [
    {
      id: 'status',
      name: 'สถานะ',
      summary: approval ? approvalState(approval.status).name : 'ยังไม่เคยอนุมัติ',
      isUnsaved: form.isUnsaved && editing?.kind === 'withdraw',
    },
    ...(shown
      ? [
          { id: 'submission', name: 'ข้อมูลที่ส่ง', summary: `ฉบับที่ ${shown.number}` },
          { id: 'documents', name: 'เอกสาร', summary: `${shown.documents.length} ไฟล์` },
          {
            id: 'decision',
            name: 'ผลการตรวจสอบ',
            summary: submissionState(shown.status).name,
            isUnsaved: form.isUnsaved && editing?.kind === 'decide',
          },
        ]
      : []),
    {
      id: 'channels',
      name: 'ช่องทาง',
      summary:
        waiting.channels > 0 ? `รอตรวจ ${waiting.channels} รายการ` : `${channels.length} รายการ`,
      isUnsaved: form.isUnsaved && !!editing && 'channel' in editing,
    },
    { id: 'history', name: 'ประวัติ', summary: `${submissions.length} ฉบับ` },
    { id: 'preview', name: 'ตัวอย่างสาธารณะ', summary: 'สิ่งที่ผู้บริโภคเห็น' },
  ]

  return (
    <div className="grid items-start gap-4 xl:grid-cols-[13rem_minmax(0,60rem)]">
      <SectionNav parts={nav} />
      <div className="min-w-0 space-y-4">
        <Section id="status">
          <Panel
            flush
            title="สถานะ"
            headingRef={statusHeading}
            aside={
              approvedNumber !== null &&
              editing?.kind !== 'withdraw' && (
                <Button variant="quiet" size="small" onClick={() => open({ kind: 'withdraw' })}>
                  ยกเลิกผลอนุมัติ
                </Button>
              )
            }
          >
            <StatusFacts verification={verification} />
            {editing?.kind === 'withdraw' && (
              <ReasonForm
                {...formProps}
                title="ยกเลิกผลอนุมัติของแบรนด์"
                consequence="แบรนด์จะไม่ผ่านการยืนยันทันที ข้อมูลสาธารณะและป้ายตรวจสอบจะหายไป และเจ้าของจะได้รับแจ้ง ฉบับที่รอผลอยู่ไม่เปลี่ยน"
                action="ยกเลิกผลอนุมัติ"
                saved="ยกเลิกผลอนุมัติแล้ว"
                isOver={approvedNumber === null}
                send={(body) =>
                  api.post('/api/v1/admin/brands/{id}/verification/withdraw', {
                    path: { id: brandId },
                    body,
                  })
                }
              />
            )}
          </Panel>
        </Section>

        {shown ? (
          <SubmissionPanels
            brandId={brandId}
            submission={shown}
            approved={comparedWith(shown, verification)}
            newer={shown === latest ? undefined : latest}
            onShow={show}
            headingRef={submissionHeading}
          />
        ) : (
          <Panel title="ข้อมูลที่ส่ง">
            <p>แบรนด์ยังไม่ได้ส่งข้อมูลให้ตรวจสอบ</p>
          </Panel>
        )}
        {shown && (
          <Section id="decision">
            <Panel
              flush
              title="ผลการตรวจสอบ"
              headingRef={decisionHeading}
              aside={
                shown.status === 'submitted' &&
                editing?.kind !== 'decide' && (
                  <Button size="small" onClick={() => open({ kind: 'decide', submission: shown })}>
                    บันทึกผลการตรวจสอบ
                  </Button>
                )
              }
            >
              <div className="px-4 pb-4 wrap-anywhere">
                <DecisionText submission={shown} />
              </div>
              {editing?.kind === 'decide' && (
                <DecisionForm
                  key={editing.submission.id}
                  {...formProps}
                  submission={editing.submission}
                  verification={verification}
                />
              )}
            </Panel>
          </Section>
        )}

        <Section id="channels">
          <Panel flush title="ช่องทาง" headingRef={channelsHeading}>
            <ChannelsTable channels={channels} onAct={(kind, channel) => open({ kind, channel })} />
            {editing && 'channel' in editing && (
              <ChannelForm
                key={`${editing.kind} ${editing.channel.id}`}
                {...formProps}
                kind={editing.kind}
                seen={editing.channel}
                current={channels.find(({ id }) => id === editing.channel.id)}
              />
            )}
          </Panel>
        </Section>

        <Section id="history">
          <Panel flush title="ประวัติ">
            <HistoryTable submissions={submissions} shown={shown} onShow={show} />
          </Panel>
        </Section>
        <Section id="preview">
          <Panel flush title="ตัวอย่างข้อมูลสาธารณะ">
            <PublicPreview brandId={brandId} />
          </Panel>
        </Section>
      </div>
      <ConfirmDialog {...form.discard}>
        <p>สิ่งที่กรอกในแบบฟอร์มที่เปิดอยู่จะหายไป</p>
      </ConfirmDialog>
    </div>
  )
}

const Section = ({ id, children }: { id: string; children: ReactNode }) => (
  <div id={id} className="scroll-mt-5">
    {children}
  </div>
)

function SubmissionPanels({
  brandId,
  submission,
  approved,
  newer,
  onShow,
  headingRef,
}: {
  brandId: string
  submission: Submission
  approved?: Submission
  /** The latest version, if an older one is shown. */
  newer?: Submission
  onShow: (submission: Submission) => void
  headingRef: Ref<HTMLHeadingElement>
}) {
  const { number, status, submittedAt, agreementVersion } = submission
  const state = submissionState(status)
  return (
    <>
      <Section id="submission">
        <Panel
          flush
          title={`ข้อมูลที่ส่ง ฉบับที่ ${number}`}
          headingRef={headingRef}
          aside={<Status tone={state.tone}>{state.name}</Status>}
        >
          <div className="space-y-2 px-4 pb-3 text-sm text-muted-foreground">
            <p>
              ส่งเมื่อ {formatTime(submittedAt)} ตามข้อตกลงฉบับที่ {agreementVersion}
              {approved && ` เทียบกับฉบับที่ ${approved.number} ที่อนุมัติไว้`}
            </p>
            {newer && (
              <Button variant="quiet" size="small" onClick={() => onShow(newer)}>
                กลับไปฉบับล่าสุด (ฉบับที่ {newer.number})
              </Button>
            )}
          </div>
          <SubmissionDetails submission={submission} approved={approved} />
        </Panel>
      </Section>
      <Section id="documents">
        <Panel flush title="เอกสาร">
          <Documents
            key={submission.id}
            brandId={brandId}
            submission={submission}
            approved={approved}
          />
        </Panel>
      </Section>
    </>
  )
}

function ChannelForm({
  kind,
  seen,
  current,
  ...formProps
}: {
  kind: ChannelAction
  seen: Channel
  /** The same channel now. Gone if the owner removed it. */
  current?: Channel
} & FormProps) {
  const { brandId } = formProps
  const name = channelName(seen)
  if (kind === 'withdraw_channel')
    return (
      <ReasonForm
        {...formProps}
        title={`ยกเลิกผลตรวจของ ${name}`}
        consequence="ช่องทางนี้จะไม่นับว่าตรวจแล้วทันที และเจ้าของจะได้รับแจ้ง การขอตรวจที่รออยู่ไม่เปลี่ยน"
        action="ยกเลิกผลตรวจ"
        saved={`ยกเลิกผลตรวจของ ${name} แล้ว`}
        isOver={current?.verification?.status !== 'verified'}
        send={(body) =>
          api.post('/api/v1/admin/brands/{id}/channels/{channelId}/withdraw', {
            path: { id: brandId, channelId: seen.id },
            body,
          })
        }
      />
    )

  // The two others are about a check that waits, so it is there.
  const checkId = seen.check?.id ?? ''
  const isOver = current?.check?.id !== checkId || current.check.status !== 'waiting'
  if (kind === 'verify')
    return (
      <VerifyChannelForm
        {...formProps}
        channelId={seen.id}
        checkId={checkId}
        name={name}
        isOver={isOver}
      />
    )
  return (
    <ReasonForm
      {...formProps}
      title={`ไม่ให้ ${name} ผ่านการตรวจ`}
      consequence="การขอตรวจครั้งนี้จะสิ้นสุด เจ้าของจะได้รับแจ้งและขอรหัสใหม่ได้ ผลตรวจเดิมที่ยังใช้ได้ไม่เปลี่ยน"
      action="บันทึกว่าไม่ผ่าน"
      saved={`บันทึกว่า ${name} ไม่ผ่านการตรวจแล้ว`}
      isOver={isOver}
      send={(body) =>
        api.post('/api/v1/admin/brands/{id}/channels/{channelId}/checks/{checkId}/refuse', {
          path: { id: brandId, channelId: seen.id, checkId },
          body,
        })
      }
    />
  )
}
