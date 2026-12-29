import { Facts, Status } from '@origin/ui'
import type { ReactNode } from 'react'
import { formatTime } from '../../shared/time'
import { approvalState, lastApproved, waitingIn } from './labels'
import type { Approval, Verification } from './queries'

/** Where the brand stands: its approval, its agreement and what waits for an operator. */
export function StatusFacts({ verification }: { verification: Verification }) {
  const { agreement } = verification
  const approved = lastApproved(verification)
  const waiting = waitingIn(verification)
  const work = [
    ...(waiting.submission ? [`ข้อมูลฉบับที่ ${waiting.submission.number}`] : []),
    ...(waiting.channels > 0 ? [`ช่องทาง ${waiting.channels} รายการ`] : []),
  ]
  const items: [string, ReactNode][] = [
    [
      'รอการตรวจสอบ',
      work.length > 0 ? <Status tone="wait">{work.join(' · ')}</Status> : 'ไม่มีรายการที่รอ',
    ],
    [
      'ผลอนุมัติ',
      approved?.approval ? (
        <ApprovalText number={approved.number} approval={approved.approval} />
      ) : (
        <Status tone="idle">ยังไม่เคยอนุมัติ</Status>
      ),
    ],
    [
      'ข้อตกลงผู้ขาย',
      agreement.acceptedAt
        ? `เจ้าของยอมรับฉบับปัจจุบัน (ฉบับที่ ${agreement.currentVersion}) เมื่อ ${formatTime(agreement.acceptedAt)}`
        : `เจ้าของยังไม่ได้ยอมรับฉบับปัจจุบัน (ฉบับที่ ${agreement.currentVersion})`,
    ],
  ]
  return <Facts items={items} />
}

/** What became of an approval, and why if an operator ended it. */
export function ApprovalText({ number, approval }: { number?: number; approval: Approval }) {
  const { name, tone } = approvalState(approval.status)
  return (
    <>
      <span className="flex flex-wrap items-center gap-x-3 gap-y-1">
        <Status tone={tone}>{name}</Status>
        <span>
          {number !== undefined && `ฉบับที่ ${number} `}
          {approval.endedAt
            ? `สิ้นสุดเมื่อ ${formatTime(approval.endedAt)}`
            : `ใช้ได้ถึง ${formatTime(approval.validUntil)}`}
        </span>
      </span>
      {approval.endReason && (
        <span className="block whitespace-pre-line">เหตุผล: {approval.endReason}</span>
      )}
    </>
  )
}
