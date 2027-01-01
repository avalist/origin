import { LoadState } from '@origin/account'
import { Button, ConfirmDialog, Facts, PageHeader, Panel, SectionNav, Status } from '@origin/ui'
import { useOpenForm } from '@origin/ui/use-open-form'
import { useQuery } from '@tanstack/react-query'
import { useEffect, useRef, useState, type ReactNode } from 'react'
import { Link, useParams, useSearchParams } from 'react-router'
import { enforcementQuery, isActive } from '../../shared/enforcement'
import type { EnforcementPart } from '../../shared/form-part'
import { isLost } from '../../shared/is-lost'
import { categoryName, fieldName } from '../../shared/labels'
import type { FormProps } from '../../shared/ReviewForm'
import { formatTime } from '../../shared/time'
import { DetailFacts, ImagesPanel, TastePanel, VariantsPanel } from './ContentPanels'
import { DecisionForm } from './DecisionForm'
import { comparedWith, latestOf, listingErrors, reviewCauseName, revisionState } from './labels'
import {
  contentQuery,
  listingBrandQuery,
  listingQuery,
  type Listing,
  type ListingId,
  type Revision,
} from './queries'
import { StartReviewForm } from './StartReviewForm'
import { HistoryTable, OutcomeText } from './Versions'

/** What operators did about the product belongs to another feature, so the app passes that part in. */
interface OtherPart {
  Enforcement: EnforcementPart
}

export function ListingPage({ Enforcement }: OtherPart) {
  const { brandId = '', productId = '' } = useParams()
  return (
    <Review key={`${brandId} ${productId}`} id={{ brandId, productId }} Enforcement={Enforcement} />
  )
}

function Review({ id, Enforcement }: { id: ListingId } & OtherPart) {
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
            สินค้า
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
          Enforcement={Enforcement}
          onNotice={setNotice}
          focusTop={() => heading.current?.focus()}
        />
      )}
    </div>
  )
}

/** A form keeps the version that the operator saw when opening it, also when that has changed since. */
type OpenForm =
  { kind: 'decide' | 'review'; revision: Revision } | { kind: 'enforcement'; form: string }

/** Everything is for reading until a form is opened. Only the latest version can be decided. */
function Sections({
  listing,
  Enforcement,
  onNotice,
  focusTop,
}: {
  listing: Listing
  onNotice: (message: string) => void
  focusTop: () => void
} & OtherPart) {
  const { brandId, revisions } = listing
  const [params, setParams] = useSearchParams()
  const versionHeading = useRef<HTMLHeadingElement>(null)
  const decisionHeading = useRef<HTMLHeadingElement>(null)

  const enforcementHeading = useRef<HTMLHeadingElement>(null)

  const form = useOpenForm<OpenForm>(({ kind }) =>
    (kind === 'enforcement' ? enforcementHeading : decisionHeading).current?.focus(),
  )
  const { editing } = form
  const isEnforcing = editing?.kind === 'enforcement'
  const decided = isEnforcing ? undefined : editing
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

  const latest = latestOf(listing)
  const wanted = params.get('version')
  // A form stays with its version, also when the brand publishes a newer one meanwhile.
  const shown =
    revisions.find(({ id, number }) =>
      decided ? id === decided.revision.id : `${number}` === wanted,
    ) ?? latest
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
  if (!shown || !latest) return null

  const passed = base && baseContent.data?.content
  const state = revisionState(shown.status)
  const nav = [
    { id: 'status', name: 'สถานะ', summary: revisionState(latest.status).name },
    { id: 'version', name: 'ข้อมูลสินค้า', summary: `ฉบับที่ ${shown.number}` },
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
      name: 'การตรวจสอบ',
      summary: `ฉบับที่ ${shown.number}`,
      isUnsaved: form.isUnsaved && !isEnforcing,
    },
    {
      id: 'enforcement',
      name: 'มาตรการ',
      summary: 'คำเตือนและการซ่อน',
      isUnsaved: form.isUnsaved && isEnforcing,
    },
    { id: 'history', name: 'ประวัติ', summary: `${revisions.length} ฉบับ` },
  ]

  return (
    <div className="grid items-start gap-4 xl:grid-cols-[13rem_minmax(0,60rem)]">
      <SectionNav parts={nav} />
      <div className="min-w-0 space-y-4">
        <Section id="status">
          <Panel flush title="สถานะ">
            <StatusFacts listing={listing} latest={latest} />
          </Panel>
        </Section>

        <Section id="version">
          <Panel
            flush
            title={`ข้อมูลสินค้า ฉบับที่ ${shown.number}`}
            headingRef={versionHeading}
            aside={<Status tone={state.tone}>{state.name}</Status>}
          >
            <div className="space-y-2 px-4 pb-3">
              <p className="text-sm wrap-anywhere text-muted-foreground">
                ส่งเผยแพร่เมื่อ {formatTime(shown.submittedAt)} โดยบัญชี {shown.submittedBy}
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
                <BaseText base={base} isReady={!!passed}>
                  <LoadState
                    query={baseContent}
                    loading="กำลังโหลดฉบับที่ใช้เทียบ"
                    texts={listingErrors}
                  />
                </BaseText>
              )}
              {shown !== latest && (
                <Button variant="quiet" size="small" onClick={() => show(latest)}>
                  กลับไปฉบับล่าสุด (ฉบับที่ {latest.number})
                </Button>
              )}
              <LoadState query={content} loading="กำลังโหลดข้อมูลสินค้า" texts={listingErrors} />
            </div>
            {content.data && <DetailFacts content={content.data.content} passed={passed} />}
          </Panel>
        </Section>
        {content.data && (
          <>
            <Section id="variants">
              <VariantsPanel content={content.data.content} passed={passed} />
            </Section>
            <Section id="taste">
              <TastePanel content={content.data.content} passed={passed} />
            </Section>
            <Section id="images">
              <ImagesPanel
                key={shown.id}
                listing={listing}
                reviewed={content.data}
                passed={passed}
              />
            </Section>
          </>
        )}

        <Section id="decision">
          <Panel
            flush
            title={`การตรวจสอบ ฉบับที่ ${shown.number}`}
            headingRef={decisionHeading}
            aside={
              shown === latest &&
              !decided &&
              (shown.status === 'review'
                ? // Only what could be read can be decided. Hiding a product does not wait for that.
                  content.data && (
                    <Button size="small" onClick={() => open({ kind: 'decide', revision: shown })}>
                      บันทึกผลการตรวจสอบ
                    </Button>
                  )
                : shown.status === 'published' && (
                    <Button
                      variant="quiet"
                      size="small"
                      onClick={() => open({ kind: 'review', revision: shown })}
                    >
                      นำเข้าตรวจสอบ
                    </Button>
                  ))
            }
          >
            <div className="px-4 pb-4 wrap-anywhere">
              <OutcomeText revision={shown} />
            </div>
            {decided?.kind === 'decide' && (
              <DecisionForm {...formProps} listing={listing} revision={decided.revision} />
            )}
            {decided?.kind === 'review' && (
              <StartReviewForm {...formProps} listing={listing} revision={decided.revision} />
            )}
          </Panel>
        </Section>

        <Section id="enforcement">
          <Enforcement
            headingRef={enforcementHeading}
            editing={editing?.kind === 'enforcement' ? editing.form : undefined}
            onOpen={(next) => open({ kind: 'enforcement', form: next })}
            formProps={formProps}
            productId={listing.productId}
          />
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
  base: { number },
  isReady,
  children,
}: {
  base: Revision
  isReady: boolean
  children: ReactNode
}) => (
  <>
    <p>
      {isReady ? 'เทียบกับ' : 'ยังไม่ได้เทียบกับ'}ฉบับที่ {number} ซึ่งเป็นฉบับล่าสุดก่อนหน้านี้ที่ผ่านการตรวจสอบ
      {isReady && ' สิ่งที่ต่างกันมีป้ายกำกับ'}
    </p>
    {children}
  </>
)

/** Where the product stands. The latest version alone decides, and only while the brand is approved. */
function StatusFacts({
  listing: { brandId, productId, brandIsEligible, category },
  latest: { number, status, reviewCause, reviewAt },
}: {
  listing: Listing
  latest: Revision
}) {
  const state = revisionState(status)
  // The part with the actions says so if they cannot be read.
  const active = useQuery(enforcementQuery(brandId)).data?.filter(isActive) ?? []
  const brandIsHidden = active.some(({ target }) => target === 'brand')
  const isInactive = !!useQuery(listingBrandQuery(brandId)).data?.isInactive
  const isHidden = active.some((action) => action.productId === productId)
  const items: [string, ReactNode][] = [
    [
      'ฉบับล่าสุด',
      <span key="latest" className="flex flex-wrap items-center gap-x-3 gap-y-1">
        <Status tone={state.tone}>{state.name}</Status>
        <span>ฉบับที่ {number}</span>
      </span>,
    ],
    ...(status === 'review' && reviewCause
      ? [
          [
            'สาเหตุที่ตรวจสอบ',
            `${reviewCauseName(reviewCause)}${reviewAt ? ` ตั้งแต่ ${formatTime(reviewAt)}` : ''}`,
          ] satisfies [string, ReactNode],
        ]
      : []),
    [
      'การแสดงผล',
      status !== 'published'
        ? 'ถูกซ่อน'
        : isHidden || brandIsHidden
          ? `ถูกซ่อนด้วยมาตรการกับ${isHidden ? 'สินค้านี้' : 'แบรนด์'} จนกว่าผู้ดูแลจะยกเลิก`
          : !brandIsEligible
            ? 'ถูกซ่อนจนกว่าแบรนด์จะมีผลอนุมัติสำหรับหมวดนี้'
            : isInactive
              ? 'ถูกซ่อนเพราะแบรนด์ไม่เคลื่อนไหว จนกว่าแบรนด์จะยืนยันว่าข้อมูลยังเป็นปัจจุบัน'
              : 'ใช้ในหน้าร้านของแบรนด์ได้ แต่ยังไม่เปิดให้ผู้บริโภคเห็น',
    ],
    [
      'แบรนด์',
      brandIsEligible ? (
        `มีผลอนุมัติสำหรับหมวด${categoryName(category)}`
      ) : (
        <Status key="brand" tone="stop">
          {brandIsHidden ? 'ถูกระงับหรือยุติ' : `ไม่มีผลอนุมัติสำหรับหมวด${categoryName(category)}ในตอนนี้`}
        </Status>
      ),
    ],
    ['หลักฐาน', 'ยังไม่มีการตรวจเอกสารสินค้าหรือเอกสารคำกล่าวอ้าง มีเฉพาะการยืนยันสิทธิ์ใช้ภาพของแบรนด์'],
  ]
  return <Facts items={items} />
}
