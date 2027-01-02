import { LoadState } from '@origin/account'
import type { CampaignView } from '@origin/storefront-view'
import { Choices } from '@origin/ui'
import { useIsWide } from '@origin/ui/use-is-wide'
import { useQuery } from '@tanstack/react-query'
import { Monitor, Smartphone } from 'lucide-react'
import { useMemo, useState } from 'react'
import { StorefrontFrame } from '../../shared/StorefrontFrame'
import { formatDay } from '../../shared/labels'
import { hasStory, isSeasonal, toContent, type CampaignValues } from './campaign-values'
import {
  campaignImageUrl,
  campaignsKey,
  previewQuery,
  type CampaignOptions,
  type PreviewFacts,
  type Season,
} from './queries'

/** The campaign as the home page will show it. What visitors cannot see now is left out. */
export function PreviewPane({
  values,
  options,
  season,
}: {
  values: CampaignValues
  options: CampaignOptions
  /** The one that it joins, once it is known. */
  season: Season | undefined
}) {
  const extra = useQuery(previewQuery)
  const [device, setDevice] = useState<'desktop' | 'phone'>('desktop')
  const isWide = useIsWide()
  const { data } = extra
  const page = useMemo(() => {
    const campaign = data && toView(values, options, data, season)
    return campaign && { campaign }
  }, [values, options, data, season])

  return (
    <section aria-label="ตัวอย่าง" className="min-w-0 lg:sticky lg:top-5">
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
      <LoadState query={extra} loading="กำลังโหลดตัวอย่าง" />
      {data && !page && (
        <p className="rounded-plate border p-4 text-muted-foreground">
          {hasStory(values.type)
            ? 'ตัวอย่างจะแสดงเมื่อเลือกสินค้าและภาพที่ลูกค้าเห็นได้ตอนนี้'
            : isSeasonal(values.type)
              ? 'ตัวอย่างจะแสดงเมื่อเลือกเทศกาลและสินค้าที่ลูกค้าเห็นได้ตอนนี้'
              : 'ตัวอย่างจะแสดงเมื่อเลือกสินค้าที่ลูกค้าเห็นได้ตอนนี้'}
        </p>
      )}
      {page && (
        <div className="h-[max(24rem,calc(100dvh-15rem))] overflow-clip rounded-plate border bg-ivory-cream-floor">
          <StorefrontFrame
            title="ตัวอย่างแคมเปญ"
            page={page}
            queryKey={campaignsKey}
            device={isWide ? device : 'phone'}
          />
        </div>
      )}
    </section>
  )
}

/** Undefined while there is too little to show. */
function toView(
  values: CampaignValues,
  options: CampaignOptions,
  { facts, notes }: PreviewFacts,
  season: Season | undefined,
): CampaignView | undefined {
  const { type } = values
  const { productIds, imageId, text } = toContent(values)
  const products = productIds.flatMap((id) => {
    const product = options.products.find((option) => option.id === id)
    return product && facts
      ? {
          ...product,
          notes: notes[id],
          cover: `/api/v1/brand/storefront/products/${id}/cover`,
          brandName: facts.publicName,
        }
      : []
  })
  if (!facts || products.length === 0) return undefined
  if (isSeasonal(type))
    return (
      season && {
        type,
        products,
        season: { name: season.name, text: season.text, lastDay: formatDay(season.lastDay) },
      }
    )
  if (!hasStory(type)) return { type, products }

  const image = options.images.find(({ id }) => id === imageId)
  return (
    image && {
      type,
      products,
      spotlight: {
        brand: { name: facts.publicName, province: facts.province },
        image: { src: campaignImageUrl(image.id), alt: image.alt },
        text: text ?? '',
      },
    }
  )
}
