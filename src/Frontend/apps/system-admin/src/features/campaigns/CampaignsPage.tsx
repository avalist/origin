import { LoadState } from '@origin/account'
import { Button, PageHeader, Select, Status, Table } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { useEffect, useRef } from 'react'
import { Link, useSearchParams } from 'react-router'
import { isLost } from '../../shared/is-lost'
import { seasonQuery } from '../../shared/season'
import { formatTime } from '../../shared/time'
import {
  campaignErrors,
  campaignState,
  filterNames,
  formatDays,
  hiddenBrand,
  typeName,
} from './labels'
import { campaignFilters, useCampaigns, type CampaignFilter } from './queries'

/** The filter and the season are kept in the address, so that a reload or Back shows the same list. */
export function CampaignsPage() {
  const [params, setParams] = useSearchParams()
  const filter = campaignFilters.find((name) => name === params.get('filter')) ?? 'submitted'
  const seasonId = params.get('seasonId') || undefined
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])

  return (
    <div className="max-w-5xl space-y-4">
      <title>แคมเปญ | Coffee Collective</title>
      <PageHeader title="แคมเปญ" headingRef={heading} />
      <Select
        aria-label="แสดงรายการ"
        value={filter}
        onChange={({ target }) =>
          setParams({
            ...(target.value !== 'submitted' && { filter: target.value }),
            ...(seasonId && { seasonId }),
          })
        }
        className="max-sm:w-full"
      >
        {campaignFilters.map((name) => (
          <option key={name} value={name}>
            {filterNames[name]}
          </option>
        ))}
      </Select>
      {seasonId && (
        <SeasonFilter id={seasonId} all={filter === 'submitted' ? '' : `?filter=${filter}`} />
      )}
      <Campaigns key={`${filter} ${seasonId}`} filter={filter} seasonId={seasonId} />
    </div>
  )
}

/** Says that the list has only one season, also when it is empty. */
function SeasonFilter({ id, all }: { id: string; all: string }) {
  const season = useQuery(seasonQuery(id))
  const name = isLost(season.error) ? undefined : season.data?.name
  return (
    <p className="flex flex-wrap gap-x-4 gap-y-1">
      <span className="wrap-anywhere">
        เฉพาะเทศกาล{' '}
        <Link to={`/seasons/${id}`} className="font-medium underline underline-offset-4">
          {name ?? 'ที่เลือก'}
        </Link>
      </span>
      <Link to={`/campaigns${all}`} className="underline underline-offset-4">
        ดูทุกแคมเปญ
      </Link>
    </p>
  )
}

function Campaigns({ filter, seasonId }: { filter: CampaignFilter; seasonId?: string }) {
  const campaigns = useCampaigns(filter, seasonId)
  const data = isLost(campaigns.error) ? undefined : campaigns.data
  const items = data?.pages.flatMap((page) => page.items)
  const isApproved = filter !== 'submitted'
  return (
    <>
      <LoadState query={{ ...campaigns, data }} loading="กำลังโหลดรายการ" texts={campaignErrors} />
      {items?.length === 0 && <p>ไม่มีรายการ</p>}
      {items && items.length > 0 && (
        <div className="overflow-clip rounded-plate border">
          <Table
            label={filterNames[filter]}
            columns={['แบรนด์', 'ประเภท', 'ช่วงวัน', ...(isApproved ? ['สถานะ'] : []), 'ส่งเมื่อ']}
          >
            <Table.Body>
              {items.map((item) => {
                const state = campaignState(item)
                return (
                  <Table.Row key={item.id} className="hover:bg-card">
                    <Table.Head>
                      <Link
                        to={`/campaigns/${item.brandId}/${item.id}`}
                        className="underline decoration-input underline-offset-4 wrap-anywhere after:absolute after:inset-0"
                      >
                        {item.brandName ?? hiddenBrand}
                      </Link>
                    </Table.Head>
                    <Table.Cell className="wrap-anywhere">
                      {typeName(item.type)}
                      {item.seasonName && ` · ${item.seasonName}`}
                    </Table.Cell>
                    <Table.Cell>{formatDays(item.firstDay, item.lastDay)}</Table.Cell>
                    {isApproved && (
                      <Table.Cell>
                        <Status tone={state.tone}>{state.name}</Status>
                      </Table.Cell>
                    )}
                    <Table.Cell className="text-muted-foreground">
                      {/* A narrow table hides its column names. */}
                      <span className="@min-[34rem]:hidden">ส่งเมื่อ </span>
                      {formatTime(item.sentAt)}
                    </Table.Cell>
                  </Table.Row>
                )
              })}
            </Table.Body>
          </Table>
        </div>
      )}
      {items && campaigns.hasNextPage && (
        <Button
          variant="quiet"
          size="small"
          loading={campaigns.isFetchingNextPage}
          onClick={() => void campaigns.fetchNextPage()}
        >
          ดูรายการเพิ่ม
        </Button>
      )}
    </>
  )
}
