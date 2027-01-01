import { categoryName, LaunchScene, Sponsored } from '@origin/storefront-view'
import { buttonVariants } from '@origin/ui'
import type { CSSProperties } from 'react'
import { coverUrl } from '../../shared/ProductGrid'
import { toCampaignProduct } from './campaign-product'
import type { Launch } from './launches'

const inThailand = (options: Intl.DateTimeFormatOptions) =>
  new Intl.DateTimeFormat('th-TH', { ...options, timeZone: 'Asia/Bangkok' })
const weekday = inThailand({ weekday: 'short' })
const date = inThailand({ day: 'numeric', month: 'short' })
const fullDate = inThailand({ weekday: 'long', day: 'numeric', month: 'long' })

/**
 * Seven days on one floor. Each product stands on the day it was first published, or on the first day of the launch
 * that its brand pays for, always with the label. Real radio buttons and CSS open a day, so it needs no JavaScript. It
 * opens on the latest day with a product.
 */
export function LaunchWeek({ days }: { days: readonly Launch[] }) {
  const latest = days.filter(({ product }) => product).at(-1)
  return (
    <section id="launch" aria-labelledby="launch-heading" className="launch">
      <div className="launch-title">
        <h1 id="launch-heading">เจ็ดวันนี้มีอะไรเปิดตัว</h1>
        <p>
          ของใหม่จากแบรนด์อิสระ
          {latest && (
            <a href="/new-releases" className="launch-more">
              ดูสินค้ามาใหม่ทั้งหมด
            </a>
          )}
        </p>
      </div>
      {latest ? (
        <fieldset className="launch-days">
          <legend className="sr-only">เลือกวันเปิดตัว</legend>
          {days.map(({ daysAgo, day, product, isSponsored }, index) => (
            <div key={daysAgo} className="launch-day" style={{ '--n': index + 1 } as CSSProperties}>
              {product && (
                <>
                  <label className="launch-pick">
                    <input
                      type="radio"
                      name="launch-day"
                      value={product.id}
                      defaultChecked={daysAgo === latest.daysAgo}
                    />
                    <span className="sr-only">
                      {fullDate.format(day)} {product.title} {categoryName(product.category)}
                    </span>
                    {/* Also names the radio button. A day on a small screen has room for the word only. */}
                    {isSponsored && (
                      <Sponsored className="launch-paid max-[72rem]:border-0 max-[72rem]:px-0 max-[72rem]:text-center max-[72rem]:text-[0.75rem] max-[72rem]:leading-[1.35]" />
                    )}
                    <img
                      src={coverUrl(product)}
                      alt=""
                      data-cover=""
                      suppressHydrationWarning
                      className="standing launch-cover"
                    />
                    <span aria-hidden="true" className="launch-name">
                      <b>{product.title}</b>
                      <span>{categoryName(product.category)}</span>
                    </span>
                  </label>
                  <LaunchScene product={toCampaignProduct(product)} isSponsored={isSponsored} />
                </>
              )}
              <p className="launch-date" aria-hidden="true">
                <span>{daysAgo === 0 ? 'วันนี้' : weekday.format(day)}</span> {date.format(day)}
              </p>
            </div>
          ))}
        </fieldset>
      ) : (
        <div className="launch-quiet">
          <p>ยังไม่มีสินค้าเปิดตัวในช่วงนี้</p>
          <a href="/new-releases" className={buttonVariants({ className: 'launch-link' })}>
            ดูสินค้ามาใหม่
          </a>
        </div>
      )}
    </section>
  )
}
