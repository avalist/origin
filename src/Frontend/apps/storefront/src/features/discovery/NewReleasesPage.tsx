import { PlainPage } from '../../shared/PlainPage'
import { ProductGrid } from '../../shared/ProductGrid'
import type { NewReleases } from './load-products'
import { NothingHere } from '../../shared/NothingHere'
import { Pages } from '../../shared/Pages'

const addressOf = (page: number) => (page > 1 ? `/new-releases?page=${page}` : '/new-releases')

export const NewReleasesPage = ({
  releases: { items, total, page, pageCount },
}: {
  releases: NewReleases
}) => (
  <PlainPage>
    <h1>มาใหม่</h1>
    <p className="mt-3 mb-10 max-w-[36rem]">สินค้าที่เผยแพร่ครั้งแรกในช่วง 90 วันที่ผ่านมา ใหม่ที่สุดอยู่ก่อน</p>
    {items.length > 0 ? (
      <section aria-labelledby="total">
        <h2 id="total" className="mb-6 text-body">
          {total.toLocaleString('en-US')} รายการ
        </h2>
        <ProductGrid
          products={items}
          showDate
          className="grid-cols-2 md:grid-cols-3 lg:grid-cols-4"
        />
      </section>
    ) : total > 0 ? (
      <NothingHere href={addressOf(1)} action="ไปหน้าแรกของรายการ">
        รายการนี้ไม่มีหน้าที่ขอ
      </NothingHere>
    ) : (
      <NothingHere href="/products" action="ดูสินค้าทั้งหมด">
        ช่วงนี้ยังไม่มีสินค้าใหม่
      </NothingHere>
    )}
    <Pages page={page} pageCount={pageCount} addressOf={addressOf} />
  </PlainPage>
)
