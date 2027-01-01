import { LoadState } from '@origin/account'
import { Button, PageHeader, Select, Table } from '@origin/ui'
import { useEffect, useRef } from 'react'
import { Link, useSearchParams } from 'react-router'
import { isLost } from '../../shared/is-lost'
import { categoryName } from '../../shared/labels'
import { formatTime } from '../../shared/time'
import { filterNames, listingErrors, reviewCauseName } from './labels'
import { listingFilters, useListings, type ListingFilter } from './queries'

/** The filter is kept in the address, so that a reload or Back shows the same list. */
export function ListingsPage() {
  const [params, setParams] = useSearchParams()
  const filter = listingFilters.find((name) => name === params.get('filter')) ?? 'review'
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])

  return (
    <div className="max-w-5xl space-y-4">
      <title>สินค้า | Coffee Collective</title>
      <PageHeader title="สินค้า" headingRef={heading} />
      <Select
        aria-label="แสดงรายการ"
        value={filter}
        onChange={({ target }) =>
          setParams(target.value === 'review' ? {} : { filter: target.value })
        }
        className="max-sm:w-full"
      >
        {listingFilters.map((name) => (
          <option key={name} value={name}>
            {filterNames[name]}
          </option>
        ))}
      </Select>
      <Listings key={filter} filter={filter} />
    </div>
  )
}

function Listings({ filter }: { filter: ListingFilter }) {
  const listings = useListings(filter)
  const data = isLost(listings.error) ? undefined : listings.data
  const items = data?.pages.flatMap((page) => page.items)
  const isReview = filter === 'review'
  const timeName = isReview ? 'รอตั้งแต่' : 'ส่งเผยแพร่เมื่อ'
  return (
    <>
      <LoadState query={{ ...listings, data }} loading="กำลังโหลดรายการ" texts={listingErrors} />
      {items?.length === 0 && <p>ไม่มีรายการ</p>}
      {items && items.length > 0 && (
        <div className="overflow-clip rounded-plate border">
          <Table
            label={filterNames[filter]}
            columns={[
              'สินค้า',
              'แบรนด์',
              'หมวดสินค้า',
              ...(isReview ? ['สาเหตุที่ตรวจสอบ'] : []),
              timeName,
            ]}
          >
            <Table.Body>
              {items.map((item) => (
                <Table.Row key={item.id} className="hover:bg-card">
                  <Table.Head>
                    <Link
                      to={`/listings/${item.brandId}/${item.productId}`}
                      className="underline decoration-input underline-offset-4 wrap-anywhere after:absolute after:inset-0"
                    >
                      {item.title}
                    </Link>
                    <span className="block text-sm font-normal text-muted-foreground">
                      ฉบับที่ {item.number}
                    </span>
                  </Table.Head>
                  <Table.Cell className="wrap-anywhere">{item.brandName}</Table.Cell>
                  <Table.Cell>{categoryName(item.category)}</Table.Cell>
                  {isReview && (
                    <Table.Cell>{item.reviewCause && reviewCauseName(item.reviewCause)}</Table.Cell>
                  )}
                  <Table.Cell className="text-muted-foreground">
                    {/* A narrow table hides its column names. */}
                    <span className="@min-[34rem]:hidden">{timeName} </span>
                    {formatTime((isReview && item.reviewAt) || item.at)}
                  </Table.Cell>
                </Table.Row>
              ))}
            </Table.Body>
          </Table>
        </div>
      )}
      {items && listings.hasNextPage && (
        <Button
          variant="quiet"
          size="small"
          loading={listings.isFetchingNextPage}
          onClick={() => void listings.fetchNextPage()}
        >
          ดูรายการเพิ่ม
        </Button>
      )}
    </>
  )
}
