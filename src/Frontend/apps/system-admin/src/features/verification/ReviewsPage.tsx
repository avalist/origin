import { LoadState } from '@origin/account'
import { Button, PageHeader, Select, Table } from '@origin/ui'
import { useEffect, useRef } from 'react'
import { Link, useSearchParams } from 'react-router'
import { formatTime } from '../../shared/time'
import { filterNames, filterTimes, reviewKindName } from './labels'
import { reviewFilters, useReviews, type ReviewFilter } from './queries'

/** The filter is kept in the address, so that a reload or Back shows the same list. */
export function ReviewsPage() {
  const [params, setParams] = useSearchParams()
  const filter = reviewFilters.find((name) => name === params.get('filter')) ?? 'waiting'
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])

  return (
    <div className="max-w-4xl space-y-4">
      <title>รายการรอตรวจสอบ | Coffee Collective</title>
      <PageHeader title="รายการรอตรวจสอบ" headingRef={heading} />
      <Select
        aria-label="แสดงรายการ"
        value={filter}
        onChange={({ target }) =>
          setParams(target.value === 'waiting' ? {} : { filter: target.value })
        }
        className="max-sm:w-full"
      >
        {reviewFilters.map((name) => (
          <option key={name} value={name}>
            {filterNames[name]}
          </option>
        ))}
      </Select>
      <Reviews key={filter} filter={filter} />
    </div>
  )
}

function Reviews({ filter }: { filter: ReviewFilter }) {
  const reviews = useReviews(filter)
  const items = reviews.data?.pages.flatMap((page) => page.items)
  return (
    <>
      <LoadState query={reviews} loading="กำลังโหลดรายการ" />
      {items?.length === 0 && <p>ไม่มีรายการ</p>}
      {items && items.length > 0 && (
        <div className="overflow-clip rounded-plate border">
          <Table label={filterNames[filter]} columns={['แบรนด์', 'เรื่อง', filterTimes[filter]]}>
            <Table.Body>
              {items.map((review) => (
                <Table.Row key={review.id} className="hover:bg-card">
                  <Table.Head>
                    <Link
                      to={`/brands/${review.brandId}/verification`}
                      className="break-words underline decoration-input underline-offset-4 after:absolute after:inset-0"
                    >
                      {review.brandName}
                    </Link>
                  </Table.Head>
                  <Table.Cell>{reviewKindName(review.kind)}</Table.Cell>
                  <Table.Cell className="text-muted-foreground">
                    {/* A narrow table hides its column names. */}
                    <span className="@min-[34rem]:hidden">{filterTimes[filter]} </span>
                    {formatTime(review.at)}
                  </Table.Cell>
                </Table.Row>
              ))}
            </Table.Body>
          </Table>
        </div>
      )}
      {reviews.hasNextPage && (
        <Button
          variant="quiet"
          size="small"
          loading={reviews.isFetchingNextPage}
          onClick={() => void reviews.fetchNextPage()}
        >
          ดูรายการเพิ่ม
        </Button>
      )}
    </>
  )
}
