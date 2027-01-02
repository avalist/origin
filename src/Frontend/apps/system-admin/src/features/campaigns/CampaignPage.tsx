import { LoadState } from '@origin/account'
import { Alert, Button, ConfirmDialog, Facts, PageHeader, Panel, Status } from '@origin/ui'
import { useOpenForm } from '@origin/ui/use-open-form'
import { useQuery } from '@tanstack/react-query'
import { useEffect, useRef, useState, type ReactNode } from 'react'
import { Link, useParams } from 'react-router'
import { isLost } from '../../shared/is-lost'
import { placesText, seasonState } from '../../shared/season'
import { formatTime } from '../../shared/time'
import { DecisionForm } from './DecisionForm'
import {
  campaignErrors,
  campaignState,
  decisionName,
  formatDays,
  hiddenBrand,
  isApprovedNow,
  isNewVersion,
  problemText,
  productTitle,
  typeName,
} from './labels'
import { PreviewPane } from './PreviewPane'
import { campaignQuery, type Campaign, type CampaignId } from './queries'

export function CampaignPage() {
  const { brandId = '', id = '' } = useParams()
  return <Review key={`${brandId} ${id}`} id={{ brandId, id }} />
}

function Review({ id }: { id: CampaignId }) {
  const query = useQuery(campaignQuery(id))
  const campaign = isLost(query.error) ? undefined : query.data
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])
  const [notice, setNotice] = useState('')
  const title = campaign ? `ตรวจสอบ ${typeName(campaign.type)}` : 'ตรวจสอบแคมเปญ'

  return (
    <div className="space-y-4">
      <title>{`${title} | Coffee Collective`}</title>
      <PageHeader
        title={title}
        headingRef={heading}
        notice={notice}
        description={campaign && (campaign.brand?.name ?? hiddenBrand)}
        back={
          <Link to="/campaigns" className="underline underline-offset-4">
            แคมเปญ
          </Link>
        }
        actions={
          <Link to={`/brands/${id.brandId}`} className="underline underline-offset-4">
            หน้าแบรนด์
          </Link>
        }
      />
      <LoadState
        query={{ ...query, data: campaign }}
        loading="กำลังโหลดแคมเปญ"
        texts={campaignErrors}
      />
      {campaign && (
        <Sections
          campaign={campaign}
          onNotice={setNotice}
          focusTop={() => heading.current?.focus()}
        />
      )}
    </div>
  )
}

/** On a narrow screen the preview stands between the facts and the decision. */
function Sections({
  campaign,
  onNotice,
  focusTop,
}: {
  campaign: Campaign
  onNotice: (message: string) => void
  focusTop: () => void
}) {
  const decisionHeading = useRef<HTMLHeadingElement>(null)
  // The form keeps the request as the operator saw it when opening the form.
  const form = useOpenForm<Campaign>(() => decisionHeading.current?.focus())
  const { brandId, decisions, problems } = campaign
  const isApproved = isApprovedNow(campaign)
  const openName = !isApproved
    ? 'บันทึกผลการตรวจสอบ'
    : problems.some(isNewVersion)
      ? 'อนุมัติอีกครั้งหรือหยุดแคมเปญ'
      : 'หยุดแคมเปญ'

  return (
    <div className="grid items-start gap-4 lg:grid-cols-[22rem_minmax(0,1fr)] lg:grid-rows-[auto_1fr] xl:grid-cols-[26rem_minmax(0,1fr)]">
      <div className="min-w-0 space-y-4">
        {problems.length > 0 && (
          <Alert>
            <p className="font-medium">
              {isApproved ? 'แคมเปญนี้แสดงบนหน้าแรกไม่ได้ตอนนี้' : 'ยังอนุมัติไม่ได้'}
            </p>
            <ul className="list-disc pl-5">
              {problems.map((problem) => (
                <li key={`${problem.code} ${problem.productId}`}>
                  {problemText(problem, campaign)}
                </li>
              ))}
            </ul>
          </Alert>
        )}
        <Panel flush title="คำขอ">
          <CampaignFacts campaign={campaign} />
        </Panel>
      </div>

      <PreviewPane campaign={campaign} />

      <Panel
        flush
        title="การตรวจสอบ"
        headingRef={decisionHeading}
        aside={
          (campaign.status === 'submitted' || isApproved) &&
          !form.editing && (
            <Button
              size="small"
              onClick={() => {
                onNotice('')
                form.open(campaign)
              }}
            >
              {openName}
            </Button>
          )
        }
      >
        <div className="px-4 pb-4">
          {decisions.length === 0 ? (
            <p>ยังไม่เคยมีผลการตรวจสอบ</p>
          ) : (
            <ul aria-label="ผลที่ผ่านมา" className="space-y-3">
              {decisions.map(({ decision, reason, decidedAt }) => (
                <li key={decidedAt}>
                  <p>
                    <span className="font-medium">{decisionName(decision)}</span>{' '}
                    <span className="text-sm text-muted-foreground">{formatTime(decidedAt)}</span>
                  </p>
                  {reason && <p className="wrap-anywhere whitespace-pre-line">{reason}</p>}
                </li>
              ))}
            </ul>
          )}
        </div>
        {form.editing && (
          <DecisionForm
            brandId={brandId}
            campaign={campaign}
            seen={form.editing}
            onUnsaved={form.setIsUnsaved}
            onSaved={(message) => {
              form.close()
              onNotice(message)
              focusTop()
            }}
            onCancel={() => form.open()}
            focusTop={focusTop}
          />
        )}
      </Panel>
      <ConfirmDialog {...form.discard}>
        <p>สิ่งที่กรอกในแบบฟอร์มที่เปิดอยู่จะหายไป</p>
      </ConfirmDialog>
    </div>
  )
}

function CampaignFacts({ campaign }: { campaign: Campaign }) {
  const { brandId, type, status, products, text, firstDay, lastDay, days, sharing, season } =
    campaign
  const state = campaignState(campaign)
  const items: [string, ReactNode][] = [
    [
      'สถานะ',
      <Status key="state" tone={state.tone}>
        {state.name}
      </Status>,
    ],
    [
      'สินค้า',
      <ul key="products">
        {products.map((product) => (
          <li key={product.id}>
            <Link
              to={`/listings/${brandId}/${product.id}`}
              className="underline underline-offset-4"
            >
              {productTitle(product)}
            </Link>
          </li>
        ))}
      </ul>,
    ],
    ...(isApprovedNow(campaign)
      ? [
          [
            'การแสดง',
            campaign.problems.length > 0
              ? 'แสดงไม่ได้ตอนนี้'
              : 'แสดงได้ในช่วงวันของแคมเปญ ขณะที่กิจกรรมแคมเปญเปิดให้แบรนด์นี้',
          ] satisfies [string, ReactNode],
        ]
      : []),
    ...(season
      ? [
          [
            'เทศกาล',
            <span key="season">
              <Link to={`/seasons/${season.id}`} className="underline underline-offset-4">
                {season.name}
              </Link>
              <span className="block text-sm text-muted-foreground">
                {seasonState(season).name} {placesText(season)}
              </span>
            </span>,
          ] satisfies [string, ReactNode],
        ]
      : []),
    ...(type === 'brand_spotlight' ? [['ข้อความ', text] satisfies [string, ReactNode]] : []),
    ['ช่วงวัน', `${formatDays(firstDay, lastDay)}${days ? ` (${days} วัน)` : ''}`],
    // The products of a season are shown together, so they share nothing by turns.
    ...(!season && (status === 'submitted' || status === 'approved')
      ? [['ใช้ตำแหน่งร่วมกัน', sharingText(sharing)] satisfies [string, ReactNode]]
      : []),
    ...(campaign.sentAt
      ? [['ส่งเมื่อ', formatTime(campaign.sentAt)] satisfies [string, ReactNode]]
      : []),
    ...(campaign.endedAt
      ? [
          [status === 'stopped' ? 'หยุดเมื่อ' : 'ยกเลิกเมื่อ', formatTime(campaign.endedAt)] satisfies [
            string,
            ReactNode,
          ],
        ]
      : []),
  ]
  return <Facts items={items} />
}

/** The server does not know the place while the product is hidden. */
const sharingText = (sharing: number | null) =>
  sharing === null
    ? 'ยังบอกไม่ได้ เพราะลูกค้าไม่เห็นสินค้านี้ตอนนี้'
    : sharing === 0
      ? 'ยังไม่มีแคมเปญของแบรนด์อื่นในช่วงนี้'
      : `มี ${sharing} แคมเปญของแบรนด์อื่นสลับแสดงในช่วงนี้`
