import { Facts } from '@origin/ui'
import type { ReactNode } from 'react'
import { Changed } from '../../shared/Changed'
import { detailNames, detailText } from './labels'
import type { Details, Submission } from './queries'

const text = (field: keyof Details, details: Details) => detailText(field, details) || 'ไม่ได้กรอก'

/** Everything the owner filled in. What differs from the approved version is marked, with what it was. */
export function SubmissionDetails({
  submission: { details },
  approved,
}: {
  submission: Submission
  approved?: Submission
}) {
  return (
    <Facts
      items={(Object.keys(detailNames) as (keyof Details)[]).map((field): [string, ReactNode] => {
        const now = text(field, details)
        const before = approved && text(field, approved.details)
        return [
          detailNames[field],
          before === undefined || before === now ? (
            now
          ) : (
            <Changed key={field} before={before}>
              {now}
            </Changed>
          ),
        ]
      })}
    />
  )
}
