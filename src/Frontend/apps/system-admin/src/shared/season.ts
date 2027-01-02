import type { components } from '@origin/api-client'
import type { StatusTone } from '@origin/ui'
import { queryOptions } from '@tanstack/react-query'
import { api } from './api'
import { formatDate } from './time'

export type Season = components['schemas']['SeasonResponse']

export const seasonQuery = (id: string) =>
  queryOptions({
    queryKey: ['season', id],
    queryFn: ({ signal }) => api.get('/api/v1/admin/seasons/{id}', { path: { id }, signal }),
  })

/** Whether it is over for good. A draft can still be moved to other days. */
export const isEnded = ({ status, phase }: Season) => status !== 'draft' && phase === 'ended'

/** The state, and what it means for brands. */
export function seasonState(season: Season): { name: string; tone: StatusTone; text: string } {
  const { status, takesRequests } = season
  if (status === 'draft') return { name: 'แบบร่าง', tone: 'idle', text: 'แบรนด์ยังไม่เห็นเทศกาลนี้' }
  if (isEnded(season))
    return { name: 'จบแล้ว', tone: 'idle', text: 'ครบทุกวันของเทศกาลแล้ว ดูได้อย่างเดียว' }
  if (takesRequests) return { name: 'เปิดรับคำขอ', tone: 'ok', text: 'แบรนด์ขอเข้าร่วมได้' }
  const text = 'แบรนด์ขอเข้าร่วมใหม่ไม่ได้ สินค้าที่อนุมัติแล้วยังแสดงในวันของเทศกาล'
  if (status === 'open') return { name: 'หมดเวลารับคำขอ', tone: 'wait', text }
  // A state from a newer API is shown as it is, so that it is never hidden.
  return status === 'closed'
    ? { name: 'ปิดรับคำขอ', tone: 'wait', text }
    : { name: status, tone: 'idle', text: '' }
}

export const seasonDays = ({ firstDay, lastDay }: Season) =>
  `${formatDate(firstDay)} – ${formatDate(lastDay)}`

/** How many products are approved. */
export const placesText = ({ approvedCount, productLimit }: Season) =>
  `อนุมัติแล้ว ${approvedCount} จาก ${productLimit} สินค้า${approvedCount >= productLimit ? ' (เต็ม)' : ''}`
