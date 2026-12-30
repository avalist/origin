import { LoadState } from '@origin/account'
import { Button, ConfirmDialog, Facts, PageHeader, Panel, SectionNav, Status } from '@origin/ui'
import { useOpenForm } from '@origin/ui/use-open-form'
import { useQuery } from '@tanstack/react-query'
import { useEffect, useRef, useState, type ReactNode } from 'react'
import { Link, useParams, useSearchParams } from 'react-router'
import { categoryName, fieldName } from '../../shared/labels'
import type { FormProps } from '../../shared/ReviewForm'
import { formatTime } from '../../shared/time'
import { DetailFacts, ImagesPanel, TastePanel, VariantsPanel } from './ContentPanels'
import { DecisionForm } from './DecisionForm'
import {
  approvalState,
  comparedWith,
  countingIn,
  lastDay,
  listingErrors,
  revisionState,
} from './labels'
import {
  contentQuery,
  isLost,
  listingQuery,
  type Listing,
  type ListingId,
  type Revision,
} from './queries'
import { ApprovalsTable, HistoryTable, OutcomeText } from './Versions'
import { WithdrawForm } from './WithdrawForm'

export function ListingPage() {
  const { brandId = '', productId = '' } = useParams()
  return <Review key={`${brandId} ${productId}`} id={{ brandId, productId }} />
}

function Review({ id }: { id: ListingId }) {
  const query = useQuery(listingQuery(id))
  const listing = isLost(query.error) ? undefined : query.data
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])
  const [notice, setNotice] = useState('')
  const title = listing ? `ตรวจสอบ ${listing.title}` : 'ตรวจสอบสินค้า'

  return (
    <div className="space-y-4">
      <title>{`${title} | Coffee Collective`}</title>
      <PageHeader
        title={title}
        headingRef={heading}
        notice={notice}
        description={listing && `${listing.brandName} · ${categoryName(listing.category)}`}
        back={
          <Link to="/listings" className="underline underline-offset-4">
            สินค้าที่ส่งตรวจสอบ
          </Link>
        }
        actions={
          <Link to={`/brands/${id.brandId}/verification`} className="underline underline-offset-4">
            การตรวจสอบแบรนด์
          </Link>
        }
      />
      <LoadState query={{ ...query, data: listing }} loading="กำลังโหลดสินค้า" texts={listingErrors} />
      {listing && (
        <Sections
          listing={listing}
          onNotice={setNotice}
          focusTop={() => heading.current?.focus()}
        />
      )}
    </div>
  )
}

/** A form keeps the version that the operator saw when opening it, also when that has changed since. */
interface OpenForm {
  kind: 'decide' | 'withdraw'
  revision: Revision
}

/** Everything is for reading until a decision is opened, and one form is open at a time. */
function Sections({
  listing,
  onNotice,
  focusTop,
}: {
  listing: Listing
  onNotice: (message: string) => void
  focusTop: () => void
}) {
  const { brandId, revisions } = listing
  const [params, setParams] = useSearchParams()
  const versionHeading = useRef<HTMLHeadingElement>(null)
  const decisionHeading = useRef<HTMLHeadingElement>(null)
  const approvalsHeading = useRef<HTMLHeadingElement>(null)

  const form = useOpenForm<OpenForm>(({ kind }) =>
    (kind === 'decide' ? decisionHeading : approvalsHeading).current?.focus(),
  )
  const { editing } = form
  const deciding = editing?.kind === 'decide' ? editing.revision : undefined
  const withdrawing = editing?.kind === 'withdraw' ? editing.revision : undefined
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

  const latest = revisions[0]
  const wanted = params.get('version')
  // A form for a decision stays with its version, also when the brand submits a newer one meanwhile.
  const shown =
    revisions.find(({ id, number }) => (deciding ? id === deciding.id : `${number}` === wanted)) ??
    latest
  const show = (revision: Revision) =>
    form.leave(() => {
      onNotice('')
      setParams(revision === latest ? {} : { version: `${revision.number}` }, { replace: true })
      versionHeading.current?.focus()
    })

  const base = shown && comparedWith(shown, listing)
  const content = useQuery({ ...contentQuery(listing, shown?.id ?? ''), enabled: !!shown })
  const baseContent = useQuery({ ...contentQuery(listing, base?.id ?? ''), enabled: !!base })
  // The server answers with at least one version.
  if (!shown) return null

  const approved = base && baseContent.data?.content
  const everApproved = revisions.filter(({ approval }) => approval)
  const counting = countingIn(listing)
  const state = revisionState(shown.status)
  const nav = [
    {
      id: 'status',
      name: 'สถานะ',
      summary: counting.length > 0 ? 'มีฉบับที่ใช้ได้' : 'ไม่มีฉบับที่ใช้ได้',
    },
    { id: 'version', name: 'ข้อมูลที่ส่ง', summary: `ฉบับที่ ${shown.number}` },
    ...(content.data
      ? [
          {
            id: 'variants',
            name: 'ขนาดและราคา',
            summary: `${content.data.content.variants.length} ขนาด`,
          },
          { id: 'taste', name: 'รสชาติ', summary: 'รสและแท็กกลิ่นรส' },
          {
            id: 'images',
            name: 'รูปภาพ',
            summary: `${content.data.content.imageIds.length} ภาพ`,
          },
        ]
      : []),
    {
      id: 'decision',
      name: 'ผลการตรวจสอบ',
      summary: state.name,
      isUnsaved: form.isUnsaved && !!deciding,
    },
    {
      id: 'approvals',
      name: 'ฉบับที่เคยอนุมัติ',
      summary: `${everApproved.length} ฉบับ`,
      isUnsaved: form.isUnsaved && !!withdrawing,
    },
    { id: 'history', name: 'ประวัติ', summary: `${revisions.length} ฉบับ` },
  ]

  return (
    <div className="grid items-start gap-4 xl:grid-cols-[13rem_minmax(0,60rem)]">
      <SectionNav parts={nav} />
      <div className="min-w-0 space-y-4">
        <Section id="status">
          <Panel flush title="สถานะ">
            <StatusFacts listing={listing} />
          </Panel>
        </Section>

        <Section id="version">
          <Panel
            flush
            title={`ข้อมูลที่ส่ง ฉบับที่ ${shown.number}`}
            headingRef={versionHeading}
            aside={<Status tone={state.tone}>{state.name}</Status>}
          >
            <div className="space-y-2 px-4 pb-3">
              <p className="text-sm wrap-anywhere text-muted-foreground">
                ส่งเมื่อ {formatTime(shown.submittedAt)} โดยบัญชี {shown.submittedBy}
              </p>
              {shown.retiredTerms.length > 0 && (
                <p className="wrap-anywhere">
                  <Status tone="stop">มีคำที่เลิกใช้แล้ว</Status>{' '}
                  {shown.retiredTerms
                    .map(({ field, label }) => `${label} (${fieldName(field)})`)
                    .join(', ')}
                </p>
              )}
              {base && (
                <BaseText base={base} isReady={!!approved}>
                  <LoadState
                    query={baseContent}
                    loading="กำลังโหลดฉบับที่ใช้เทียบ"
                    texts={listingErrors}
                  />
                </BaseText>
              )}
              {latest && shown !== latest && (
                <Button variant="quiet" size="small" onClick={() => show(latest)}>
                  กลับไปฉบับล่าสุด (ฉบับที่ {latest.number})
                </Button>
              )}
              <LoadState query={content} loading="กำลังโหลดข้อมูลที่ส่ง" texts={listingErrors} />
            </div>
            {content.data && <DetailFacts content={content.data.content} approved={approved} />}
          </Panel>
        </Section>
        {content.data && (
          <>
            <Section id="variants">
              <VariantsPanel content={content.data.content} approved={approved} />
            </Section>
            <Section id="taste">
              <TastePanel content={content.data.content} approved={approved} />
            </Section>
            <Section id="images">
              <ImagesPanel
                key={shown.id}
                listing={listing}
                reviewed={content.data}
                approved={approved}
              />
            </Section>
          </>
        )}

        <Section id="decision">
          <Panel
            flush
            title="ผลการตรวจสอบ"
            headingRef={decisionHeading}
            aside={
              // Only what could be read can be decided.
              shown.status === 'submitted' &&
              content.data &&
              !deciding && (
                <Button size="small" onClick={() => open({ kind: 'decide', revision: shown })}>
                  บันทึกผลการตรวจสอบ
                </Button>
              )
            }
          >
            <div className="px-4 pb-4 wrap-anywhere">
              <OutcomeText revision={shown} />
            </div>
            {deciding && (
              <DecisionForm
                key={deciding.id}
                {...formProps}
                listing={listing}
                revision={deciding}
              />
            )}
          </Panel>
        </Section>

        <Section id="approvals">
          <Panel flush title="ฉบับที่เคยอนุมัติ" headingRef={approvalsHeading}>
            {everApproved.length > 0 ? (
              <ApprovalsTable
                revisions={everApproved}
                onWithdraw={(revision) => open({ kind: 'withdraw', revision })}
              />
            ) : (
              <p className="px-4 pb-4">ยังไม่เคยอนุมัติ</p>
            )}
            {withdrawing && (
              <WithdrawForm
                key={withdrawing.id}
                {...formProps}
                listing={listing}
                revision={withdrawing}
              />
            )}
          </Panel>
        </Section>

        <Section id="history">
          <Panel flush title="ประวัติ">
            <HistoryTable revisions={revisions} shown={shown} onShow={show} />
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

/** Which version the marks refer to. Without that version nothing is marked, and this says so. */
const BaseText = ({
  base: { number, approval },
  isReady,
  children,
}: {
  base: Revision
  isReady: boolean
  children: ReactNode
}) => (
  <>
    <p>
      {isReady ? 'เทียบกับ' : 'ยังไม่ได้เทียบกับ'}ฉบับที่ {number} ที่อนุมัติไว้
      {approval && ` (${approvalState(approval.state).name})`}
      {isReady && ' สิ่งที่ต่างกันมีป้ายกำกับ'}
    </p>
    {children}
  </>
)

/** Where the product stands: what waits, what counts and what an approval would rest on. */
function StatusFacts({ listing }: { listing: Listing }) {
  const { revisions, brandIsEligible, category } = listing
  const waiting = revisions.find(({ status }) => status === 'submitted')
  const counting = countingIn(listing).flatMap(({ number, approval }) =>
    approval ? `ฉบับที่ ${number} ถึง ${lastDay(approval.validUntil)}` : [],
  )
  const items: [string, ReactNode][] = [
    [
      'รอการตรวจสอบ',
      waiting ? (
        <span key="waiting" className="flex flex-wrap items-center gap-x-3 gap-y-1">
          <Status tone="wait">ฉบับที่ {waiting.number}</Status>
          <span>ตั้งแต่ {formatTime(waiting.submittedAt)}</span>
        </span>
      ) : (
        'ไม่มีฉบับที่รอ'
      ),
    ],
    ['ฉบับที่ใช้ได้', counting.length > 0 ? counting.join(' · ') : 'ไม่มี'],
    [
      'แบรนด์',
      brandIsEligible ? (
        `มีผลอนุมัติสำหรับหมวด${categoryName(category)}`
      ) : (
        <Status key="brand" tone="stop">
          ไม่มีผลอนุมัติสำหรับหมวด{categoryName(category)}ในตอนนี้
        </Status>
      ),
    ],
    ['หลักฐาน', 'ยังไม่มีการตรวจเอกสารสินค้าหรือเอกสารคำกล่าวอ้าง มีเฉพาะการยืนยันสิทธิ์ใช้ภาพของแบรนด์'],
  ]
  return <Facts items={items} />
}
