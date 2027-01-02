import { formatDay } from '../../shared/day'
import { DiscoveredCard, productGrid } from '../../shared/ProductGrid'
import { NothingHere } from '../../shared/NothingHere'
import { Pages } from '../../shared/Pages'
import type { Favorites } from './load-saved'
import { notShown, SavedFrame } from './SavedFrame'
import { SaveForm } from '../../shared/SaveForms'

const path = '/favorites'
const addressOf = (page: number) => (page > 1 ? `${path}?page=${page}` : path)

export const FavoritesPage = ({
  favorites: { items, total, page, pageCount },
  problem,
}: {
  favorites: Favorites
  problem: unknown
}) => (
  <SavedFrame path={path} problem={problem}>
    {items.length > 0 ? (
      <section aria-labelledby="total">
        <h2 id="total" className="mb-6 text-body">
          {total.toLocaleString('en-US')} รายการ
        </h2>
        <ul className={`${productGrid} grid-cols-2 md:grid-cols-3 lg:grid-cols-4`}>
          {items.map(({ productId, savedAt, card }) => {
            const savedOn = `บันทึกเมื่อ ${formatDay(savedAt)}`
            const remove = (
              <SaveForm
                action="/favorites/remove"
                id={productId}
                returnTo={addressOf(page)}
                label="เลิกบันทึก"
                of={card?.title ?? `รายการที่${savedOn}`}
              />
            )
            return card ? (
              <DiscoveredCard key={productId} card={card}>
                {remove}
              </DiscoveredCard>
            ) : (
              <li
                key={productId}
                className="min-w-0 space-y-3 self-start rounded-plate border border-edge p-4"
              >
                <p>{notShown}</p>
                <p className="text-muted-foreground">{savedOn}</p>
                {remove}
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
      <NothingHere href="/products" action="ดูสินค้าทั้งหมด">
        ยังไม่ได้บันทึกสินค้า กดบันทึกได้ที่หน้าของสินค้าแต่ละชิ้น
      </NothingHere>
    )}
    <Pages page={page} pageCount={pageCount} addressOf={addressOf} />
  </SavedFrame>
)
