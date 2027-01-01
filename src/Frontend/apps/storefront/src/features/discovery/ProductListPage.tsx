import { Alert } from '@origin/ui'
import { PlainPage } from '../../shared/PlainPage'
import { ProductGrid } from '../../shared/ProductGrid'
import type { findProducts, FoundProducts } from './load-products'
import { NothingHere } from './NothingHere'
import { Pages } from './Pages'
import { ProductFilters, SortChoice, TasteChoices, unusableId } from './ProductFilters'
import { choicesOf, productsAddress, type ProductQuery } from './product-query'

export function ProductListPage({
  query,
  answer,
}: {
  query: ProductQuery
  answer: Awaited<ReturnType<typeof findProducts>>
}) {
  const choices = choicesOf(query)
  const unusable = 'unusable' in answer ? answer.unusable : []
  const filters = 'found' in answer ? answer.found.filters : []
  // Without an answer there are no options to show, so what can be used is sent along.
  const kept =
    'found' in answer
      ? []
      : choices.filter(
          ([name]) =>
            !['q', 'minPrice', 'maxPrice', 'sort'].includes(name) && !unusable.includes(name),
        )
  const tastes = filters.find(({ field }) => field === 'taste')
  return (
    <PlainPage>
      <h1 className="wrap-anywhere">{query.q ? `ผลการค้นหา “${query.q}”` : 'สินค้าทั้งหมด'}</h1>
      {!query.q && <p className="mt-1">จากทุกร้าน เริ่มจากรสที่ชอบ แล้วค่อยเลือกให้แคบลง</p>}
      <div className="mt-6 space-y-6">
        {unusable.length > 0 && (
          <Alert id={unusableId}>
            <p className="font-semibold">ค้นหาแบบนี้ไม่ได้</p>
            {messagesFor(unusable).map((message) => (
              <p key={message}>{message}</p>
            ))}
          </Alert>
        )}
        {tastes && (
          <TasteChoices filter={tastes} allHref={productsAddress({ ...query, taste: undefined })} />
        )}
      </div>
      <div className="mt-8 grid items-start gap-x-[clamp(2rem,4vw,4rem)] gap-y-8 min-[60rem]:grid-cols-[16rem_minmax(0,1fr)]">
        <section aria-label="ตัวกรอง">
          <ProductFilters query={query} filters={filters} kept={kept} unusable={unusable} />
          {choices.some(([name]) => name !== 'sort') && (
            <a
              href="/products"
              className="mt-2 inline-flex min-h-11 items-center underline underline-offset-4 hover:no-underline"
            >
              ล้างทั้งหมด
            </a>
          )}
        </section>
        {'found' in answer && <Results query={query} found={answer.found} />}
      </div>
    </PlainPage>
  )
}

function Results({ query, found }: { query: ProductQuery; found: FoundProducts }) {
  const { items, total, page, pageCount } = found
  const isNarrowed = choicesOf(query).some(([name]) => name !== 'sort')
  return (
    <section aria-labelledby="total" className="min-w-0">
      <div className="mb-6 flex flex-wrap items-center justify-between gap-x-6 gap-y-3">
        <h2 id="total" className="text-body text-muted-foreground">
          {total.toLocaleString('en-US')} รายการ
        </h2>
        <SortChoice query={query} />
      </div>
      {items.length > 0 ? (
        <ProductGrid products={items} className="grid-cols-2 md:grid-cols-3" />
      ) : total > 0 ? (
        <NothingHere href={productsAddress(query)} action="ไปหน้าแรกของรายการ">
          รายการนี้ไม่มีหน้าที่ขอ
        </NothingHere>
      ) : isNarrowed ? (
        <NothingHere href="/products" action="ล้างทั้งหมด">
          ไม่พบสินค้าที่ตรงกับที่เลือก
        </NothingHere>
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
