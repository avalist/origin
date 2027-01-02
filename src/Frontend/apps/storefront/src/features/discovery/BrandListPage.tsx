import { PlainPage } from '../../shared/PlainPage'
import type { BrandList } from './load-products'
import { NothingHere } from '../../shared/NothingHere'
import { Pages } from '../../shared/Pages'
import { ShopRow } from './Shops'

const addressOf = (category?: string, page = 1) => {
  const params = new URLSearchParams({
    ...(category && { category }),
    ...(page > 1 && { page: String(page) }),
  })
  return params.size ? `/brands?${params}` : '/brands'
}

/** All brands that have products now, or those of one category. In the order of their names, so without a rank. */
export const BrandListPage = ({
  category,
  list: { categories, shops, total, page, pageCount },
}: {
  category?: string
  list: BrandList
}) => (
  <PlainPage>
    <h1>แบรนด์ทั้งหมด</h1>
    <p className="mt-1">เรียงตามตัวอักษร กดที่แบรนด์เพื่อเข้าไปดูร้าน</p>
    {categories.length > 0 && (
      <nav aria-label="หมวดที่แบรนด์ขาย" className="mt-4 md:mt-6">
        <ul className="flex flex-wrap gap-2">
          {[{ value: undefined, label: 'ทุกหมวด' }, ...categories].map(({ value, label }) => (
            <li key={label}>
              <a
                href={addressOf(value)}
                aria-current={value === category ? 'true' : undefined}
                className="inline-flex min-h-11 items-center rounded-pill border border-edge px-4 hover:bg-card aria-[current]:border-foreground aria-[current]:bg-foreground aria-[current]:font-medium aria-[current]:text-background"
              >
                {label}
              </a>
            </li>
          ))}
        </ul>
      </nav>
    )}
    {shops.length > 0 ? (
      <section aria-labelledby="total" className="mt-8">
        <h2 id="total" className="mb-3 text-body text-muted-foreground">
          {total.toLocaleString('en-US')} แบรนด์
        </h2>
        <ul className="divide-y border-y">
          {shops.map((shop) => (
            <ShopRow key={shop.slug} shop={shop} />
          ))}
        </ul>
      </section>
    ) : (
      <div className="mt-8">
        {total > 0 ? (
          <NothingHere href={addressOf(category)} action="ไปหน้าแรกของรายการ">
            รายการนี้ไม่มีหน้าที่ขอ
          </NothingHere>
        ) : category ? (
          <NothingHere href="/brands" action="ดูแบรนด์ทั้งหมด">
            ยังไม่มีแบรนด์ในหมวดนี้
          </NothingHere>
        ) : (
          <NothingHere>ยังไม่มีแบรนด์ในตอนนี้</NothingHere>
        )}
      </div>
    )}
    <Pages page={page} pageCount={pageCount} addressOf={(number) => addressOf(category, number)} />
  </PlainPage>
)
