import { LockKeyhole } from 'lucide-react'
import { isSensitiveRight, rightName, shortRightName } from '../../shared/labels'

/** The rights of one person, short enough to compare between rows. */
export function RightsTags({ rights }: { rights: string[] }) {
  if (rights.length === 0) return <span className="text-sm text-muted-foreground">ไม่มีสิทธิ์</span>
  return (
    <ul className="flex flex-wrap gap-1">
      {rights.map((right) => (
        <li
          key={right}
          title={rightName(right)}
          className="inline-flex items-center gap-1 rounded-[0.3125rem] bg-card px-1.5 py-0.5 text-sm whitespace-nowrap"
        >
          {isSensitiveRight(right) && <LockKeyhole className="size-3 shrink-0" />}
          {shortRightName(right)}
        </li>
      ))}
    </ul>
  )
}
