import { formatDay } from '../../shared/day'
import { NothingHere } from '../../shared/NothingHere'
import { Pages } from '../../shared/Pages'
import type { Follows } from './load-saved'
import { notShown, SavedFrame } from './SavedFrame'
import { SaveForm } from '../../shared/SaveForms'

const path = '/following/brands'
const addressOf = (page: number) => (page > 1 ? `${path}?page=${page}` : path)

export const FollowsPage = ({
  follows: { items, total, page, pageCount },
  problem,
}: {
  follows: Follows
  problem: unknown
}) => (
  <SavedFrame path={path} problem={problem}>
    {items.length > 0 ? (
      <section aria-labelledby="total">
        <h2 id="total" className="mb-3 text-body">
          {total.toLocaleString('en-US')} ร้าน
        </h2>
        <ul className="divide-y border-y">
          {items.map(({ brandId, followedAt, brand }) => {
            const followedOn = `ติดตามเมื่อ ${formatDay(followedAt)}`
            return (
              <li
                key={brandId}
                className="flex flex-wrap items-center justify-between gap-x-6 gap-y-3 py-4"
              >
                <div className="min-w-0">
                  {brand ? (
                    <h3 className="text-title font-semibold wrap-anywhere">
                      <a
                        href={
                          brand.hasPage
                            ? `/${brand.slug}`
                            : `/products?${new URLSearchParams({ brand: brand.slug })}`
                        }
                        className="inline-block py-1.5 decoration-1 underline-offset-[0.25em] hover:underline"
                      >
                        {brand.name}
                      </a>
                    </h3>
                  ) : (
                    <p>{notShown}</p>
                  )}
                  <p className="text-muted-foreground">{followedOn}</p>
                </div>
                <SaveForm
                  action="/following/unfollow"
                  id={brandId}
                  returnTo={addressOf(page)}
                  label="เลิกติดตาม"
                  of={brand?.name ?? `รายการที่${followedOn}`}
                />
              </li>
            )
          })}
        </ul>
      </section>
    ) : total > 0 ? (
      <NothingHere href={path} action="ไปหน้าแรกของรายการ">
        รายการนี้ไม่มีหน้าที่ขอ
      </NothingHere>
    ) : (
      <NothingHere href="/brands" action="ดูแบรนด์ทั้งหมด">
        ยังไม่ได้ติดตามร้านไหน กดติดตามได้ที่หน้าร้านหรือหน้าสินค้า
      </NothingHere>
    )}
    <Pages page={page} pageCount={pageCount} addressOf={addressOf} />
  </SavedFrame>
)
