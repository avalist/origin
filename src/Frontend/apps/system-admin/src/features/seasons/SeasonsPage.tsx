import { LoadState } from '@origin/account'
import { buttonVariants, PageHeader, Status, Table } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { Plus } from 'lucide-react'
import { useEffect, useRef } from 'react'
import { Link, useLocation } from 'react-router'
import { isLost } from '../../shared/is-lost'
import { seasonDays, seasonState, type Season } from '../../shared/season'
import { seasonErrors } from './labels'
import { seasonsQuery } from './queries'

export function SeasonsPage() {
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])
  const { notice = '' } = (useLocation().state ?? {}) as { notice?: string }
  const seasons = useQuery(seasonsQuery)
  const data = isLost(seasons.error) ? undefined : seasons.data

  return (
    <div className="max-w-5xl space-y-4">
      <title>เทศกาล | Coffee Collective</title>
      <PageHeader
        title="เทศกาล"
        headingRef={heading}
        notice={notice}
        description="แบรนด์ขอเข้าร่วมเทศกาลด้วยสินค้าแบรนด์ละ 1 รายการ แต่ละวันมีได้เทศกาลเดียว"
        actions={
          data && (
            <Link to="/seasons/new" className={buttonVariants()}>
              <Plus />
              สร้างเทศกาล
            </Link>
          )
        }
      />
      <LoadState query={{ ...seasons, data }} loading="กำลังโหลดเทศกาล" texts={seasonErrors} />
      {data?.length === 0 && <p>ยังไม่มีเทศกาล</p>}
      {data && data.length > 0 && <SeasonsTable seasons={data} />}
    </div>
  )
}

const SeasonsTable = ({ seasons }: { seasons: Season[] }) => (
  <div className="overflow-clip rounded-plate border">
    <Table label="เทศกาล" columns={['ชื่อ', 'ช่วงวัน', 'สถานะ', 'อนุมัติแล้ว', 'รอตรวจสอบ']}>
      <Table.Body>
        {seasons.map((season) => {
          const state = seasonState(season)
          return (
            <Table.Row key={season.id} className="hover:bg-card">
              <Table.Head>
                <Link
                  to={`/seasons/${season.id}`}
                  className="underline decoration-input underline-offset-4 wrap-anywhere after:absolute after:inset-0"
                >
                  {season.name}
                </Link>
              </Table.Head>
              <Table.Cell>
                {seasonDays(season)}
                {season.status !== 'draft' && season.phase === 'running' && (
                  <span className="block text-sm text-muted-foreground">อยู่ในช่วงเทศกาล</span>
                )}
              </Table.Cell>
              <Table.Cell>
                <Status tone={state.tone}>{state.name}</Status>
              </Table.Cell>
              <Table.Cell>
                {/* A narrow table hides its column names. */}
                <span className="@min-[34rem]:hidden">อนุมัติแล้ว </span>
                {season.approvedCount} จาก {season.productLimit}
              </Table.Cell>
              <Table.Cell>
                <span className="@min-[34rem]:hidden">รอตรวจสอบ </span>
                {season.waitingCount}
              </Table.Cell>
            </Table.Row>
          )
        })}
      </Table.Body>
    </Table>
  </div>
)
