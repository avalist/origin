import { LoadState } from '@origin/account'
import { buttonVariants, PageHeader, Status, Table } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { Plus } from 'lucide-react'
import { useEffect, useRef } from 'react'
import { Link, useLocation } from 'react-router'
import { useLostAccess } from '../../shared/access'
import { InactiveNotice } from '../../shared/InactiveNotice'
import { campaignErrors, campaignState, closedText, formatDays, typeName } from './labels'
import { campaignsKey, campaignsQuery, optionsQuery, type CampaignSummary } from './queries'

export function CampaignsPage() {
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])
  const { notice = '' } = (useLocation().state ?? {}) as { notice?: string }
  const campaigns = useQuery(campaignsQuery)
  const options = useQuery(optionsQuery)
  const isLost = useLostAccess(campaigns.error ?? options.error, campaignsKey)
  const items = isLost ? undefined : campaigns.data
  const known = isLost ? undefined : options.data

  return (
    <div className="space-y-4">
      <title>แคมเปญ | Coffee Collective</title>
      <PageHeader
        title="แคมเปญ"
        headingRef={heading}
        notice={notice}
        description={
          <>
            ขอแสดงสินค้าหรือแบรนด์บนหน้าแรก โดยมีป้ายสปอนเซอร์กำกับ
            {known &&
              ` ตอนนี้มีแคมเปญที่รอตรวจสอบหรืออนุมัติแล้ว ${known.openCount} จาก ${known.openLimit} รายการ`}
          </>
        }
        actions={
          known?.isOpen && (
            <Link to="/campaigns/new" className={buttonVariants()}>
              <Plus />
              ขอแคมเปญใหม่
            </Link>
          )
        }
      />
      <InactiveNotice />
      {known && !known.isOpen && (
        <p>
          <Status tone="wait">ยังไม่เปิด</Status> {closedText}
        </p>
      )}
      <LoadState
        query={{
          ...(campaigns.error ? campaigns : { ...campaigns, error: options.error }),
          refetch: () => Promise.all([campaigns.refetch(), options.refetch()]),
          data: items,
        }}
        loading="กำลังโหลดแคมเปญ"
        texts={campaignErrors}
      />
      {items && <CampaignsTable items={items} />}
    </div>
  )
}

const CampaignsTable = ({ items }: { items: readonly CampaignSummary[] }) => (
  <div className="overflow-clip rounded-plate border">
    {items.length === 0 ? (
      <p className="p-4">ยังไม่มีแคมเปญ</p>
    ) : (
      <Table label="แคมเปญ" columns={['ประเภท', 'สินค้า', 'ช่วงวัน', 'สถานะ']}>
        <Table.Body>
          {items.map((campaign) => {
            const { id, type, seasonName, products, firstDay, lastDay } = campaign
            const state = campaignState(campaign)
            return (
              <Table.Row key={id}>
                <Table.Head>
                  <Link
                    to={`/campaigns/${id}`}
                    className="underline decoration-input underline-offset-4 after:absolute after:inset-0"
                  >
                    {[typeName(type), seasonName].filter(Boolean).join(' · ')}
                  </Link>
                </Table.Head>
                <Table.Cell wide>
                  <span className="wrap-anywhere">
                    {products.map(({ title }) => title ?? 'ไม่พบชื่อสินค้า').join(', ') || 'ยังไม่ได้เลือก'}
                  </span>
                </Table.Cell>
                <Table.Cell>{formatDays(firstDay, lastDay)}</Table.Cell>
                <Table.Cell>
                  <Status tone={state.tone}>{state.name}</Status>
                </Table.Cell>
              </Table.Row>
            )
          })}
        </Table.Body>
      </Table>
    )}
  </div>
)
