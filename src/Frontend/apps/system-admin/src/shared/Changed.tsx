import { Status } from '@origin/ui'
import type { ReactNode } from 'react'

/** A value that differs from an earlier version, with what it was there. */
export const Changed = ({
  before,
  beforeName = 'ที่อนุมัติไว้',
  children,
}: {
  before: string
  /** What the earlier value is called. */
  beforeName?: string
  children: ReactNode
}) => (
  <>
    <span className="flex flex-wrap items-center gap-x-3 gap-y-1">
      <span className="min-w-0">{children}</span>
      <Status tone="wait">เปลี่ยน</Status>
    </span>
    <span className="block text-sm whitespace-pre-line text-muted-foreground">
      {beforeName}: {before}
    </span>
  </>
)
