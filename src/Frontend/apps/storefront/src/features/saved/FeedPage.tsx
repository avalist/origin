import { buttonVariants } from '@origin/ui'
import { formatDay } from '../../shared/day'
import { ProductGrid } from '../../shared/ProductGrid'
import { NothingHere } from '../../shared/NothingHere'
import type { Feed } from './load-saved'
import { SavedFrame } from './SavedFrame'

const path = '/following'

/** The date stands above, so a restock is told as something of that day. The card says what is true now. */
const kindNames: Record<string, string> = {
  release: 'สินค้าใหม่',
  restock: 'กลับมามีขายในวันนั้น',
  update: 'ข่าวจากร้าน',
}

/** @param isOlder Whether this is not the first page. */
export const FeedPage = ({
  feed: { items, next, followsAny },
  isOlder,
}: {
  feed: Feed
  isOlder: boolean
}) => (
  <SavedFrame path={path}>
    {items.length > 0 ? (
      <ol className="divide-y border-y">
        {items.map((item) => (
          <FeedEntry key={item.id} item={item} />
        ))}
      </ol>
    ) : !followsAny ? (
      <NothingHere href="/brands" action="ดูแบรนด์ทั้งหมด">
        ติดตามร้านที่ชอบ แล้วสินค้าใหม่กับข่าวของร้านจะมาอยู่ที่นี่
      </NothingHere>
    ) : isOlder ? (
      <NothingHere href={path} action="กลับไปล่าสุด">
        ไม่มีรายการที่เก่ากว่านี้
      </NothingHere>
    ) : (
      <NothingHere href="/new-releases" action="ดูสินค้ามาใหม่จากทุกร้าน">
        ร้านที่คุณติดตามยังไม่มีอะไรใหม่ในช่วง 90 วันที่ผ่านมา
      </NothingHere>
    )}
    {items.length > 0 && (isOlder || next) && (
      <nav aria-label="หน้าของรายการ" className="flex flex-wrap gap-3">
        {isOlder && (
          <a href={path} className={buttonVariants({ variant: 'quiet' })}>
            กลับไปล่าสุด
          </a>
        )}
        {next && (
          <a
            href={`${path}?${new URLSearchParams({ before: next })}`}
            rel="next"
            className={buttonVariants({ variant: 'quiet' })}
          >
            เก่ากว่านี้
          </a>
        )}
      </nav>
    )}
  </SavedFrame>
)

/** The brand's own words are only ever shown as text. */
const FeedEntry = ({
  item: { kind, occurredAt, brandName, card, text, isEdited },
}: {
  item: Feed['items'][number]
}) => (
  <li className="grid gap-x-10 gap-y-4 py-8 md:grid-cols-[minmax(0,18rem)_minmax(0,1fr)]">
    <div className="min-w-0">
      <p className="text-muted-foreground">
        <time dateTime={occurredAt}>{formatDay(occurredAt)}</time>
        {isEdited && ' · แก้ไขแล้ว'}
      </p>
      <h2 className="text-title font-semibold wrap-anywhere">
        {[brandName, kindNames[kind]].filter(Boolean).join(' · ')}
      </h2>
    </div>
    <div className="min-w-0 space-y-6">
      {text && <p className="max-w-[36rem] wrap-anywhere whitespace-pre-line">{text}</p>}
      {card && (
        <ProductGrid products={[card]} showBrand={false} className="max-w-[14rem] grid-cols-1" />
      )}
    </div>
  </li>
)
