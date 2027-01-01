import { categoryName, tasteName } from '@origin/storefront-view'
import { coverUrl } from '../../shared/ProductGrid'
import type { TasteScene } from './load-products'

const descriptions: Record<string, string> = {
  fresh: 'ผลไม้ เปรี้ยวสว่าง',
  sweet: 'ดอกไม้ น้ำผึ้ง',
  smooth: 'ถั่ว ช็อกโกแลต',
  intense: 'คั่วเข้ม โกโก้เข้ม',
}

/**
 * Four words, and the scene of the chosen one. Real radio buttons and CSS do the work, so it needs no JavaScript. It
 * opens on a taste that has products, if
 * possible not the first, whose orange is already the colour of the stage above.
 */
export function TastePicker({ scenes }: { scenes: readonly TasteScene[] }) {
  const filled = scenes.filter(({ products }) => products.length > 0)
  const first = filled.find(({ taste }) => taste === 'sweet') ?? filled[0] ?? scenes[0]
  return (
    <section aria-labelledby="taste-heading" className="tastes">
      <div className="taste-pick">
        <h2 id="taste-heading">วันนี้อยากได้รสไหน</h2>
        <fieldset className="taste-words">
          <legend className="sr-only">เลือกรส</legend>
          {scenes.map(({ taste }) => (
            <label key={taste} className="taste-word">
              <input
                type="radio"
                name="home-taste"
                value={taste}
                defaultChecked={taste === first?.taste}
                aria-describedby={`about-${taste}`}
              />
              <span>{tasteName(taste)}</span>
              <small id={`about-${taste}`}>{descriptions[taste]}</small>
            </label>
          ))}
        </fieldset>
      </div>
      {scenes.map((scene) => (
        <Scene key={scene.taste} scene={scene} />
      ))}
    </section>
  )
}

const Scene = ({ scene: { taste, products, total } }: { scene: TasteScene }) => (
  <div data-taste={taste} className="taste-plate taste-scene">
    {products.length > 0 ? (
      <ul>
        {products.map(({ id, slug, brandId, coverImageId, title, brandName, category }) => (
          <li key={id}>
            <a href={`/${slug}/products/${id}`}>
              <span className="taste-stand">
                {coverImageId && (
                  <img
                    src={coverUrl({ id, brandId, coverImageId })}
                    alt=""
                    loading="lazy"
                    data-cover=""
                    suppressHydrationWarning
                    className="standing"
                  />
                )}
              </span>
              <span className="taste-caption">
                <b>{title}</b>
                <span>{brandName}</span>
                <span>{categoryName(category)}</span>
              </span>
            </a>
          </li>
        ))}
      </ul>
    ) : (
      total === 0 && <p className="taste-none">ยังไม่มีสินค้ารสนี้ในตอนนี้</p>
    )}
    <a href={`/products?taste=${taste}`} className="taste-all">
      ดูทั้งหมด{total !== null && total > 0 && ` ${total.toLocaleString('en-US')} รายการ`}
      <span className="sr-only"> รส{tasteName(taste)}</span>
    </a>
  </div>
)
