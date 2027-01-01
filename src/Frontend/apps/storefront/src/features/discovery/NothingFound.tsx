import { buttonVariants } from '@origin/ui'
import { ProductGrid } from '../../shared/ProductGrid'
import type { FoundProducts } from './load-products'
import type { loadWaysOn, WayOn } from './load-ways-on'
import { nameOf } from './ProductFilters'
import { choicesOf, productsAddress, type ProductQuery } from './product-query'

/** More of them would be harder to choose from than the filters. */
const mostWays = 4
/** Full rows of both two and three. */
const mostProducts = 6

/**
 * A search without products. It leads to what would find something if it asked for a little less, and shows the closest
 * of these. If nothing would, it leads to the categories.
 */
export function NothingFound({
  query,
  filters,
  waysOn: { ways, all },
}: {
  query: ProductQuery
  filters: FoundProducts['filters']
  waysOn: Awaited<ReturnType<typeof loadWaysOn>>
}) {
  const [closest] = ways
  const categories = all?.filters.find(({ field }) => field === 'category')?.options ?? []
  const links = closest
    ? ways.slice(0, mostWays).map((way) => ({
        href: productsAddress(way.query),
        name: nameOfWay(way, filters),
        count: way.found.total,
      }))
    : categories.map(({ value, label, count }) => ({
        href: productsAddress({ category: value }),
        name: label,
        count,
      }))
  const hasFilters = choicesOf(query).some(([name]) => !['q', 'sort'].includes(name))
  const shown = closest?.found ?? all
  const shownAddress = productsAddress(closest?.query ?? {})
  return (
    <div className="space-y-[clamp(2.5rem,5vw,4rem)]">
      <div className="rounded-panel bg-card px-(--pad) py-[clamp(1.75rem,4vw,3rem)]">
        <p className="text-title">
          ไม่พบสินค้าที่ตรงกับ{!query.q ? 'ที่เลือก' : hasFilters ? 'คำค้นและตัวกรอง' : 'คำค้น'}
        </p>
        {links.length > 0 && (
          <>
            <p id="ways-on" className="mt-1">
              {closest ? 'ลองแบบนี้แทน' : 'ลองสะกดอีกแบบ หรือเลือกดูตามหมวด'}
            </p>
            <ul
              aria-labelledby="ways-on"
              className="mt-4 divide-y divide-edge border-y border-edge"
            >
              {links.map(({ href, name, count }) => (
                <li key={href}>
                  <a
                    href={href}
                    className="group flex min-h-12 items-center justify-between gap-x-6 py-2"
                  >
                    <span className="min-w-0 font-medium wrap-anywhere underline-offset-4 group-hover:underline">
                      {name}
                    </span>{' '}
                    <span className="shrink-0 text-muted-foreground">{countOf(count)}</span>
                  </a>
                </li>
              ))}
            </ul>
          </>
        )}
        <a href="/products" className={buttonVariants({ variant: 'quiet', className: 'mt-6' })}>
          ล้างทั้งหมด
        </a>
      </div>
      {shown && shown.items.length > 0 && (
        <section aria-labelledby="instead">
          <div className="mb-3 flex flex-wrap items-baseline justify-between gap-x-6 md:mb-6">
            <h2 id="instead" className="text-title wrap-anywhere">
              {closest ? `ถ้า${nameOfWay(closest, filters)}` : 'สินค้าจากทุกร้าน'}
            </h2>
            <a
              href={shownAddress}
              className="inline-flex min-h-11 items-center underline underline-offset-4 hover:no-underline"
            >
              ดูทั้ง {countOf(shown.total)}
            </a>
          </div>
          <ProductGrid
            products={shown.items.slice(0, mostProducts)}
            className="grid-cols-2 md:grid-cols-3"
          />
        </section>
      )}
    </div>
  )
}

const countOf = (total: number) => `${total.toLocaleString('en-US')} รายการ`

/** What the visitor does, so that it also reads well after “ถ้า”. */
function nameOfWay({ query, leavesOut }: WayOn, filters: FoundProducts['filters']): string {
  if (leavesOut === 'words') return `ค้นแค่ “${query.q}”`
  if (leavesOut === 'q') return 'ไม่ใช้คำค้น'
  if (leavesOut === 'filters') return `ค้น “${query.q}” โดยไม่ใช้ตัวกรอง`
  const { filter } = leavesOut
  if (filter === 'price') return 'ไม่จำกัดราคา'
  const chosen = filters
    .find(({ field }) => field === filter)
    ?.options.filter((option) => option.chosen)
    .map(({ label }) => `“${label}”`)
    .join(' ')
  return `ไม่จำกัด${nameOf(filter) ?? 'ตัวกรอง'}${chosen ? ` ${chosen}` : ''}`
}
