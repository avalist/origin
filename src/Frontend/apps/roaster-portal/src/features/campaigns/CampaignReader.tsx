import { Facts, Panel } from '@origin/ui'
import { useMemo } from 'react'
import { formatTime } from '../../shared/labels'
import { hasStory, toValues } from './campaign-values'
import { Decisions } from './Decisions'
import { formatDays, placesText, problemText, seasonText, typeName } from './labels'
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
  const { type, products, text, imageId, imageAlt, firstDay, lastDay, sentAt, endedAt, season } =
    campaign
  const values = useMemo(() => toValues(campaign), [campaign])
  const isImageShown = options?.images.some(({ id }) => id === imageId)
  const isApproved = campaign.phase === 'upcoming' || campaign.phase === 'running'
  const causes = isApproved
    ? [
        ...campaign.problems.map((problem) => problemText(problem, campaign)),
        ...(options && !options.isOpen ? ['แคมเปญปิดอยู่ชั่วคราว'] : []),
      ]
    : []
  const waiting = campaign.status === 'submitted' && season ? campaign.problems : []
  return (
    <div className="grid items-start gap-5 lg:grid-cols-[22rem_minmax(0,1fr)] xl:grid-cols-[26rem_minmax(0,1fr)]">
      <div className="min-w-0 space-y-4">
        {causes.length > 0 && (
          <Panel title="แคมเปญนี้แสดงบนหน้าแรกไม่ได้ตอนนี้">
            <ul className="list-disc space-y-1 pl-5">
              {causes.map((cause) => (
                <li key={cause}>{cause}</li>
              ))}
            </ul>
            <p>เมื่อสาเหตุหมดไป แคมเปญจะแสดงในวันที่เหลือ วันที่เสียไปจะไม่ได้คืน</p>
          </Panel>
        )}
        {waiting
          .filter(({ code }) => code === 'season_full' || code === 'season_over')
          .map((problem) => (
            <p
              key={problem.code}
              className="rounded-thumb bg-status-wait-bg px-3 py-2 text-status-wait"
            >
              {problemText(problem, campaign)}
            </p>
          ))}
        <Decisions items={campaign.decisions} />
        <Panel flush title="คำขอ">
          <Facts
            items={[
              ['ประเภท', typeName(type)],
              ...(season
                ? ([
                    ['เทศกาล', season.name],
                    ['สินค้าในเทศกาล', placesText(season)],
                  ] satisfies [string, string][])
                : []),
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
              ...(endedAt
                ? [
                    [
                      campaign.status === 'stopped' ? 'หยุดเมื่อ' : 'ยกเลิกเมื่อ',
                      formatTime(endedAt),
                    ] as [string, string],
                  ]
                : []),
            ]}
          />
        </Panel>
        <p className="text-sm text-muted-foreground">
          {season ? seasonText : 'แคมเปญในตำแหน่งเดียวกันสลับกันแสดง ไม่รับประกันจำนวนครั้งที่แสดง'}
        </p>
      </div>
      {options && <PreviewPane values={values} options={options} season={season ?? undefined} />}
    </div>
  )
}
