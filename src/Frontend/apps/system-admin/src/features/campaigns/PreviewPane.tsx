import { CampaignPreview, type CampaignView } from '@origin/storefront-view'
import { Choices } from '@origin/ui'
import { useIsWide } from '@origin/ui/use-is-wide'
import { Monitor, Smartphone } from 'lucide-react'
import { useState } from 'react'
import { StorefrontFrame } from '../../shared/StorefrontFrame'
import { formatDay } from '../../shared/time'
import { productTitle } from './labels'
import { coverUrl, imageUrl, type Campaign } from './queries'

/** The campaign as the home page will show it. What visitors cannot see now is left out. */
export function PreviewPane({ campaign }: { campaign: Campaign }) {
  const [device, setDevice] = useState<'desktop' | 'phone'>('desktop')
  const isWide = useIsWide()
  const view = toView(campaign)
  return (
    <section
      aria-label="ตัวอย่าง"
      className="min-w-0 lg:sticky lg:top-5 lg:col-start-2 lg:row-span-2 lg:row-start-1"
    >
      <div className="mb-2.5 flex min-h-10 flex-wrap items-center justify-between gap-3">
        <h2>ตัวอย่างบนหน้าแรก</h2>
        <Choices
          label="ขนาดหน้าจอ"
          className="flex shrink-0 max-lg:hidden"
          value={device}
          onChange={setDevice}
          options={[
            { value: 'desktop', name: 'คอมพิวเตอร์', icon: <Monitor /> },
            { value: 'phone', name: 'มือถือ', icon: <Smartphone /> },
          ]}
        />
      </div>
      {view ? (
        <StorefrontFrame title="ตัวอย่างแคมเปญ" device={isWide ? device : 'phone'}>
          <CampaignPreview {...view} />
        </StorefrontFrame>
      ) : (
        <p className="rounded-plate border p-4 text-muted-foreground">
          ไม่มีตัวอย่าง เพราะลูกค้าไม่เห็นแบรนด์ สินค้า หรือภาพของแคมเปญนี้ตอนนี้
        </p>
      )}
    </section>
  )
}

/** Undefined while there is too little to show. */
function toView(campaign: Campaign): CampaignView | undefined {
  const { type, brand, text, imageId, imageAlt, problems, season } = campaign
  if (!brand) return undefined
  const products = campaign.products.flatMap((product) => {
    const { id, revisionId, category, taste, notes } = product
    return revisionId && category && taste
      ? {
          id,
          title: productTitle(product),
          category,
          taste,
          notes,
          cover: coverUrl(campaign, id, revisionId),
          brandName: brand.name,
        }
      : []
  })
  if (products.length === 0) return undefined
  if (season)
    return {
      type,
      products,
      season: { name: season.name, text: season.text, lastDay: formatDay(season.lastDay) },
    }
  if (type !== 'brand_spotlight') return { type, products }
  if (!imageId || problems.some(({ code }) => code === 'image_not_shown')) return undefined
  return {
    type,
    products,
    spotlight: {
      brand: { name: brand.name, province: brand.province },
      image: { src: imageUrl(campaign), alt: imageAlt ?? '' },
      text: text ?? '',
    },
  }
}
