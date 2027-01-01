import { Panel } from '@origin/ui'
import { formatTime } from '../../shared/labels'
import { decisionName } from './labels'
import type { Decision } from './queries'

/** Every answer of the operators, latest first. Absent without any. */
export const Decisions = ({ items }: { items: readonly Decision[] }) =>
  items.length > 0 && (
    <Panel title="ผลการตรวจสอบ">
      <ul aria-label="ผลการตรวจสอบ" className="space-y-3">
        {items.map(({ decision, reason, decidedAt }) => (
          <li key={decidedAt}>
            <p>
              <span className="font-medium">{decisionName(decision)}</span>{' '}
              <span className="text-sm text-muted-foreground">{formatTime(decidedAt)}</span>
            </p>
            {reason && <p className="wrap-anywhere whitespace-pre-line">{reason}</p>}
          </li>
        ))}
      </ul>
    </Panel>
  )
