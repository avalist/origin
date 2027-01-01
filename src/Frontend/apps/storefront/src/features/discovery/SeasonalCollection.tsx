import { categoryName } from '@origin/storefront-view'
import { formatDay } from '../../shared/day'
import { Pack } from '../../shared/Pack'
import { season } from '../../shared/sample-campaigns'
import { Sponsored } from '../../shared/Sponsored'
import type { Campaigns } from './load-campaigns'

/** Products of several brands for one occasion, until the day it ends. */
export const SeasonalCollection = ({
  products,
  now,
}: {
  products: Campaigns['season']
  now: Date
}) => (
  <section aria-labelledby="season-heading" className="season">
    <div className="season-title">
      <h2 id="season-heading">{season.name}</h2>
      <div>
        <p className="max-w-[28rem]">{season.text}</p>
        <p className="mt-3">
          ถึง {formatDay(new Date(now.getTime() + season.daysLeft * 86_400_000).toISOString())}{' '}
          <Sponsored className="ml-1" />
        </p>
      </div>
    </div>
    <ul>
      {products.map((product) => (
        <li key={product.id} className="relative">
          <div className="season-stand">
            <Pack src={product.cover} />
          </div>
          <h3 className="text-[1.125rem] leading-[1.45] font-semibold text-page-ivory">
            <a href={product.href} className="stretched">
              {product.title}
            </a>
          </h3>
          <p>{product.brand.name}</p>
          <p>{categoryName(product.category)}</p>
        </li>
      ))}
    </ul>
  </section>
)
