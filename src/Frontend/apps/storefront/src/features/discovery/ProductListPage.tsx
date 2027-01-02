import { Alert } from '@origin/ui'
import { PlainPage } from '../../shared/PlainPage'
import { ProductGrid } from '../../shared/ProductGrid'
import type { findProducts, FoundProducts } from './load-products'
import type { loadWaysOn } from './load-ways-on'
import { NothingFound } from './NothingFound'
import { NothingHere } from '../../shared/NothingHere'
import { Pages } from '../../shared/Pages'
import { ProductFilters, SortChoice, TasteChoices, unusableId } from './ProductFilters'
import { choicesOf, productsAddress, type ProductQuery } from './product-query'

type WaysOn = Awaited<ReturnType<typeof loadWaysOn>>

export function ProductListPage({
  query,
  answer,
  waysOn,
}: {
  query: ProductQuery
  answer: Awaited<ReturnType<typeof findProducts>>
  /** Only if nothing was found. */
  waysOn?: WaysOn
}) {
  const choices = choicesOf(query)
  const unusable = 'unusable' in answer ? answer.unusable : []
  const filters = 'found' in answer ? answer.found.filters : []
  // Tastes and the order are links outside the form. Without an answer there are no options to show either, so then
  // everything that can be used is sent along.
  const kept = choices.filter(([name]) =>
    'found' in answer
      ? ['taste', 'sort'].includes(name)
      : !['q', 'minPrice', 'maxPrice'].includes(name) && !unusable.includes(name),
  )
  const tastes = filters.find(({ field }) => field === 'taste')
  return (
    <PlainPage>
      <h1 className="wrap-anywhere">{query.q ? `ผลการค้นหา “${query.q}”` : 'สินค้าทั้งหมด'}</h1>
      {!query.q && <p className="mt-1 max-md:hidden">จากทุกร้าน เริ่มจากรสที่ชอบ แล้วค่อยเลือกให้แคบลง</p>}
      <div className="mt-4 space-y-6 md:mt-6">
        {unusable.length > 0 && (
          <Alert id={unusableId}>
            <p className="font-semibold">ค้นหาแบบนี้ไม่ได้</p>
            {messagesFor(unusable).map((message) => (
              <p key={message}>{message}</p>
            ))}
          </Alert>
        )}
        {tastes && <TasteChoices query={query} filter={tastes} />}
      </div>
      <div className="relative mt-4 grid items-start gap-x-[clamp(2rem,4vw,4rem)] gap-y-2 md:mt-8 min-[60rem]:grid-cols-[16rem_minmax(0,1fr)]">
        <section aria-label="ตัวกรอง">
          <ProductFilters query={query} filters={filters} kept={kept} unusable={unusable} />
          {!('found' in answer) && <ClearAll />}
        </section>
        {'found' in answer && <Results query={query} found={answer.found} waysOn={waysOn} />}
      </div>
    </PlainPage>
  )
}

const ClearAll = () => (
  <a
    href="/products"
    className="inline-flex min-h-11 items-center underline underline-offset-4 hover:no-underline"
  >
    ล้างทั้งหมด
  </a>
)

function Results({
  query,
  found,
  waysOn = { ways: [] },
}: {
  query: ProductQuery
  found: FoundProducts
  waysOn?: WaysOn
}) {
  const { items, total, page, pageCount } = found
  const isNarrowed = choicesOf(query).some(([name]) => name !== 'sort')
  return (
    <section aria-labelledby="total" className="min-w-0">
      <div className="mb-3 flex flex-wrap items-center justify-between gap-x-6 md:mb-6">
        {/* Below 60rem it stands beside the button of the filters, which are above. */}
        <div className="flex items-center gap-x-4 max-[60rem]:absolute max-[60rem]:top-0 max-[60rem]:right-0 max-[60rem]:min-h-12">
          <h2 id="total" className="text-body text-muted-foreground">
            {total.toLocaleString('en-US')} รายการ
          </h2>
          {isNarrowed && total > 0 && <ClearAll />}
        </div>
        {total > 0 && <SortChoice query={query} />}
      </div>
      {items.length > 0 ? (
        <ProductGrid products={items} className="grid-cols-2 md:grid-cols-3" />
      ) : total > 0 ? (
        <NothingHere href={productsAddress(query)} action="ไปหน้าแรกของรายการ">
          รายการนี้ไม่มีหน้าที่ขอ
        </NothingHere>
      ) : isNarrowed ? (
        <NothingFound query={query} filters={found.filters} waysOn={waysOn} />
      ) : (
        <NothingHere>ยังไม่มีสินค้าในตอนนี้</NothingHere>
      )}
      <Pages
        page={page}
        pageCount={pageCount}
        addressOf={(number) => productsAddress(query, number)}
      />
    </section>
  )
}

const messages: Record<string, string> = {
  q: 'คำค้นใช้ได้ไม่เกิน 100 ตัวอักษร และไม่เกิน 8 คำ',
  minPrice: 'ราคาต้องเป็นจำนวนเต็ม 0 ถึง 1,000,000 บาท และราคาต่ำสุดต้องไม่เกินราคาสูงสุด',
  sort: 'ไม่มีการเรียงแบบที่ขอ',
  page: 'ไม่มีหน้าที่ขอ',
}

/** What to change, each once. */
const messagesFor = (unusable: readonly string[]) => [
  ...new Set(
    unusable.map(
      (field) =>
        messages[field === 'maxPrice' ? 'minPrice' : field] ?? 'เลือกได้ไม่เกิน 20 ข้อในแต่ละตัวกรอง',
    ),
  ),
]
