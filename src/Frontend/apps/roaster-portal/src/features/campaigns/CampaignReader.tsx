import { Facts, Panel } from '@origin/ui'
import { useMemo } from 'react'
import { formatTime } from '../../shared/labels'
import { hasStory, toValues } from './campaign-values'
import { Decisions } from './Decisions'
import { formatDays, typeName } from './labels'
import { PreviewPane } from './PreviewPane'
import { campaignImageUrl, type Campaign, type CampaignOptions } from './queries'

/** A request that waits, is approved or is over. */
export function CampaignReader({
  campaign,
  options,
}: {
  campaign: Campaign
  /** Undefined until it is known what visitors can see. */
  options: CampaignOptions | undefined
}) {
  const { type, products, text, imageId, imageAlt, firstDay, lastDay, sentAt, endedAt } = campaign
  const values = useMemo(() => toValues(campaign), [campaign])
  const isImageShown = options?.images.some(({ id }) => id === imageId)
  return (
    <div className="grid items-start gap-5 lg:grid-cols-[22rem_minmax(0,1fr)] xl:grid-cols-[26rem_minmax(0,1fr)]">
      <div className="min-w-0 space-y-4">
        <Decisions items={campaign.decisions} />
        <Panel flush title="คำขอ">
          <Facts
            items={[
              ['ประเภท', typeName(type)],
              ['สินค้า', products.map(({ title }) => title ?? 'ไม่พบชื่อสินค้า').join(', ')],
              ...(hasStory(type)
                ? ([
                    [
                      'ภาพ',
                      imageId && isImageShown ? (
                        <img
                          src={campaignImageUrl(imageId)}
                          alt={imageAlt || 'ภาพใหญ่ด้านบนของหน้าร้าน'}
                          className="h-20 rounded-thumb border object-cover"
                        />
                      ) : (
                        'ลูกค้าไม่เห็นภาพนี้ตอนนี้'
                      ),
                    ],
                    ['ข้อความ', text],
                  ] satisfies Parameters<typeof Facts>[0]['items'])
                : []),
              ['ช่วงวัน', formatDays(firstDay, lastDay)],
              ['ส่งเมื่อ', sentAt ? formatTime(sentAt) : 'ยังไม่ได้ส่ง'],
              ...(endedAt ? [['ยกเลิกเมื่อ', formatTime(endedAt)] as [string, string]] : []),
            ]}
          />
        </Panel>
        <p className="text-sm text-muted-foreground">
          แคมเปญในตำแหน่งเดียวกันสลับกันแสดง ไม่รับประกันจำนวนครั้งที่แสดง
        </p>
      </div>
      {options && <PreviewPane values={values} options={options} />}
    </div>
  )
}
