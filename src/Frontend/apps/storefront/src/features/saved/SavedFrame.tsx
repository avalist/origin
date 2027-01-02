import type { ReactNode } from 'react'
import { PlainPage } from '../../shared/PlainPage'
import { savedPages, SavedLinks } from '../../shared/SavedLinks'
import { SaveProblem } from '../../shared/SaveForms'

/** The frame of the three pages that only the consumer sees. */
export const SavedFrame = ({
  path,
  problem,
  children,
}: {
  path: (typeof savedPages)[number][0]
  problem?: unknown
  children: ReactNode
}) => (
  <PlainPage>
    <h1>{savedPages.find(([href]) => href === path)?.[1]}</h1>
    <nav aria-label="สิ่งที่คุณติดตามและบันทึก" className="mt-2 mb-8">
      <SavedLinks current={path} />
    </nav>
    <div className="space-y-8">
      <SaveProblem problem={problem} />
      {children}
    </div>
  </PlainPage>
)

/** The same words for every reason, because the reason is not for the consumer. */
export const notShown = 'รายการนี้ไม่แสดงในตอนนี้'
