import { categoryName, tasteName } from '@origin/storefront-view'
import { Pack } from '../../shared/Pack'
import { Sponsored } from '../../shared/Sponsored'
import type { Campaigns } from './load-campaigns'

/** One paid product for each taste, apart from the normal products. CSS shows the one of the taste chosen above it. */
export const FeaturedProducts = ({ products }: { products: Campaigns['featured'] }) => (
  <section aria-label="สินค้าสปอนเซอร์ในรสที่เลือก">
    {products.map(({ id, taste, category, title, href, cover, brand, notes }) => (
      <div key={id} data-taste={taste} className="taste-plate featured">
        <div className="featured-pack">
          <Pack src={cover} />
        </div>
        <div className="featured-text">
          <p>
            รส{tasteName(taste)}เหมือนกัน แต่เป็น{categoryName(category)} <Sponsored className="ml-1" />
          </p>
          <h3>
            <a href={href}>{title}</a>
          </h3>
          <p>{[brand.name, notes].filter(Boolean).join(' · ')}</p>
        </div>
      </div>
    ))}
  </section>
)
