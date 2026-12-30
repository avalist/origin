import { Status } from '@origin/ui'
import type { ReactNode } from 'react'

/** A value that differs from the approved version, with what it was there. */
export const Changed = ({ before, children }: { before: string; children: ReactNode }) => (
  <>
    <span className="flex flex-wrap items-center gap-x-3 gap-y-1">
      <span className="min-w-0">{children}</span>
      <Status tone="wait">เปลี่ยน</Status>
    </span>
    <span className="block text-sm whitespace-pre-line text-muted-foreground">
      ที่อนุมัติไว้: {before}
    </span>
  </>
)
