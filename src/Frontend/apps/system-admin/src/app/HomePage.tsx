import { Button, PageHeader, Panel, Spinner, Status, Table } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { useBrands } from '../features/brands/queries'
import { typeName } from '../features/campaigns/labels'
import { useCampaigns } from '../features/campaigns/queries'
import { useFailedWork } from '../features/failed-work/queries'
import { useListings } from '../features/listings/queries'
import { useNotices } from '../features/notices/queries'
import { PlatformStatus } from '../features/platform-status/PlatformStatus'
import { activityName } from '../features/stage-controls/labels'
import { controlsQuery } from '../features/stage-controls/queries'
import { useReviews } from '../features/verification/queries'
import { RecoveryHold } from '../features/stage-controls/RecoveryHold'

/** One kind of work that waits for an operator. The server gives no totals, so a count covers what is loaded. */
interface Work {
  to: string
  name: string
  query: {
    data: unknown
    isPending: boolean
    isError: boolean
    isFetching: boolean
    refetch: () => unknown
  }
  /** Names of the first ones, where a name helps to decide. */
  names: string[]
  count: number
  hasMore: boolean
}

function useWork() {
  const controls = useQuery(controlsQuery)
  const failed = useFailedWork()
  const brands = useBrands()
  const notices = useNotices()
  const reviews = useReviews('waiting')
  const listings = useListings('review')
  const campaigns = useCampaigns('submitted')

  const paused = controls.data?.activities.flatMap((control) => [
    ...(control.pause ? [activityName(control.activity)] : []),
    ...control.brands
      .filter(({ pause }) => pause)
      .map((brand) => `${activityName(control.activity)} (${brand.brandName ?? 'แบรนด์เดียว'})`),
  ])
  const expired = brands.data?.pages
    .flatMap((page) => page.items)
    .filter(({ ownerState }) => ownerState === 'expired')
  const waiting = reviews.data?.pages.flatMap((page) => page.items)
  const products = listings.data?.pages.flatMap((page) => page.items)
  const requests = campaigns.data?.pages.flatMap((page) => page.items)
  const work: Work[] = [
    {
      to: '/reviews',
      name: 'แบรนด์และช่องทางที่รอตรวจสอบ',
      query: reviews,
      // A brand can wait for more than one thing.
      names: [...new Set(waiting?.map((review) => review.brandName))],
      count: waiting?.length ?? 0,
      hasMore: reviews.hasNextPage,
    },
    {
      to: '/listings',
      name: 'สินค้าที่รอตรวจสอบ',
      query: listings,
      names: products?.map(({ title }) => title) ?? [],
      count: products?.length ?? 0,
      hasMore: listings.hasNextPage,
    },
    {
      to: '/campaigns',
      name: 'แคมเปญที่รอตรวจสอบ',
      query: campaigns,
      names: [...new Set(requests?.map(({ brandName, type }) => brandName ?? typeName(type)))],
      count: requests?.length ?? 0,
      hasMore: campaigns.hasNextPage,
    },
    {
      to: '/stage-controls',
      name: 'กิจกรรมที่หยุดชั่วคราว',
      query: controls,
      names: paused ?? [],
      count: paused?.length ?? 0,
      hasMore: false,
    },
    {
      to: '/failed-work',
      name: 'งานเบื้องหลังที่ล้มเหลวหรือถูกกักไว้',
      query: failed,
      names: [],
      count: failed.data?.pages.flatMap((page) => page.items).length ?? 0,
      hasMore: failed.hasNextPage,
    },
    {
      to: '/brands?owner=expired',
      name: 'คำเชิญเจ้าของแบรนด์ที่หมดอายุ',
      query: brands,
      names: expired?.map((brand) => brand.name) ?? [],
      count: expired?.length ?? 0,
      hasMore: brands.hasNextPage,
    },
    {
      to: '/notices',
      name: 'การแจ้งเตือนที่ยังไม่ได้อ่าน',
      query: notices,
      names: [],
      count:
        notices.data?.pages.flatMap((page) => page.items.filter(({ readAt }) => !readAt)).length ??
        0,
      hasMore: notices.hasNextPage,
    },
  ]
  return { work, hold: controls.data?.recoveryHold ?? 'off' }
}

export function HomePage() {
  const { work, hold } = useWork()
  const waiting = work.filter(({ count, query }) => count > 0 || query.isError)
  const isPending = work.some(({ query }) => query.isPending)

  return (
    <div className="max-w-4xl space-y-4">
      <title>พอร์ทัลผู้ดูแลระบบ | Coffee Collective</title>
      <PageHeader title="พอร์ทัลผู้ดูแลระบบ" />
      <RecoveryHold hold={hold} />
      <Panel title="งานที่ต้องดู" flush>
        {waiting.length > 0 && (
          <Table label="งานที่ต้องดู" columns={['เรื่อง', 'รายการ', 'จำนวน']}>
            <Table.Body>
              {waiting.map((item) => (
                <WorkRow key={item.to} work={item} />
              ))}
            </Table.Body>
          </Table>
        )}
        {isPending && (
          <div className="px-4 py-3">
            <Spinner>กำลังตรวจสอบงาน</Spinner>
          </div>
        )}
        {!isPending && waiting.length === 0 && (
          <p className="px-4 pt-1 pb-4">
            {work.some(({ hasMore }) => hasMore) ? 'ไม่พบงานที่ต้องดูในรายการล่าสุด' : 'ไม่มีงานที่ต้องดูตอนนี้'}
          </p>
        )}
      </Panel>
      <PlatformStatus />
    </div>
  )
}

function WorkRow({ work: { to, name, query, names, count, hasMore } }: { work: Work }) {
  const others = names.length - 3
  return (
    <Table.Row className="hover:bg-card">
      <Table.Head>
        <Link
          to={to}
          className="underline decoration-input underline-offset-4 after:absolute after:inset-0"
        >
          {name}
        </Link>
      </Table.Head>
      <Table.Cell className="break-words text-muted-foreground">
        {query.isError ? (
          <span className="flex flex-wrap items-center gap-3">
            {query.data ? 'อัปเดตไม่ได้ อาจไม่ตรงกับตอนนี้' : 'ตรวจสอบไม่ได้'}
            {/* Above the link that covers the row. */}
            <Button
              variant="quiet"
              size="small"
              className="relative z-10"
              aria-label={`ลองอีกครั้ง – ${name}`}
              loading={query.isFetching}
              onClick={() => void query.refetch()}
            >
              ลองอีกครั้ง
            </Button>
          </span>
        ) : (
          names.slice(0, 3).join(' · ') + (others > 0 ? ` และอีก ${others}` : '')
        )}
      </Table.Cell>
      <Table.Cell>
        {count > 0 && (
          <Status tone="wait">{hasMore ? `อย่างน้อย ${count}` : `${count} รายการ`}</Status>
        )}
      </Table.Cell>
    </Table.Row>
  )
}
