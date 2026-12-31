import { Status } from '@origin/ui'
import { formatDay } from '../../shared/time'
import type { BrandDetail } from './queries'

/** The last day on which someone from the brand used the brand portal. */
export const LastActive = ({
  brand: { lastActiveOn, isInactive },
}: {
  brand: Pick<BrandDetail, 'lastActiveOn' | 'isInactive'>
}) => (
  <span className="flex flex-wrap items-center gap-x-3 gap-y-1">
    {lastActiveOn ? formatDay(lastActiveOn) : 'ยังไม่มีบันทึก'}
    {isInactive && <Status tone="wait">ไม่เคลื่อนไหว</Status>}
  </span>
)
