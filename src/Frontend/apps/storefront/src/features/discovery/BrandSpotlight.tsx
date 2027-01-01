import { categoryName } from '@origin/storefront-view'
import { buttonVariants } from '@origin/ui'
import { Pack } from '../../shared/Pack'
import { spotlight } from '../../shared/sample-campaigns'
import { Sponsored } from '../../shared/Sponsored'
import type { Campaigns } from './load-campaigns'

/** One brand: its name over a picture of its work, and its products on the seam below. Absent without products. */
export function BrandSpotlight({ products }: { products: Campaigns['spotlight'] }) {
  const [first] = products
  if (!first) return null
  const { brand, category } = first
  return (
    <section aria-labelledby="spotlight-heading" className="spotlight">
      <img
        src="/home/tea-leaf.webp"
        alt="มือกำลังเด็ดยอดชาอ่อนในสวน"
        loading="lazy"
        className="spotlight-photo"
      />
      <div className="spotlight-name">
        <h2 id="spotlight-heading">{brand.name}</h2>
        <p>
          แบรนด์{categoryName(category)}จาก{brand.province} <Sponsored className="ml-1" />
        </p>
      </div>
      <div className="spotlight-floor">
        <div className="max-w-[30rem]">
          <p className="text-[1.25rem] leading-[1.65]">{spotlight.text}</p>
          {brand.href && (
            <a
              href={brand.href}
              className={buttonVariants({ variant: 'quiet', className: 'mt-6' })}
            >
              ไปหน้าร้าน{brand.name}
            </a>
          )}
        </div>
        <ul>
          {products.map(({ id, title, category, notes, href, cover }) => (
            <li key={id} className="relative">
              <Pack src={cover} />
              <h3 className="mt-4 text-title">
                <a href={href} className="stretched">
                  {title}
                </a>
              </h3>
              <p>{[categoryName(category), notes].filter(Boolean).join(' · ')}</p>
            </li>
          ))}
        </ul>
      </div>
    </section>
  )
}
