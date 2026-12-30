import type { ReactNode } from 'react'
import { formatTime } from '../../shared/labels'
import { lastDay } from './labels'
import type { Revision } from './queries'

/** Keeps the lines that an operator wrote. */
export const Reason = ({ text }: { text: string }) => (
  <span className="whitespace-pre-line">{text}</span>
)

/** What became of a version after it was submitted. */
export function revisionOutcome({
  recalledAt,
  decidedAt,
  reason,
  approval,
}: Revision): [string, ReactNode][] {
  const facts: [string, ReactNode][] = []
  if (recalledAt) facts.push(['ดึงกลับเมื่อ', formatTime(recalledAt)])
  if (decidedAt) facts.push(['ตรวจสอบเมื่อ', formatTime(decidedAt)])
  if (reason) facts.push(['เหตุผลจากผู้ตรวจ', <Reason key="reason" text={reason} />])
  if (approval?.endedAt) facts.push(['ยกเลิกเมื่อ', formatTime(approval.endedAt)])
  else if (approval) facts.push(['วันสุดท้ายที่ใช้ได้', lastDay(approval.validUntil)])
  if (approval?.endReason)
    facts.push(['เหตุผลที่ยกเลิก', <Reason key="end" text={approval.endReason} />])
  return facts
}

export const revisionFacts = (revision: Revision): [string, ReactNode][] => [
  ['ฉบับ', `ฉบับที่ ${revision.number} ส่งเมื่อ ${formatTime(revision.submittedAt)}`],
  ...revisionOutcome(revision),
]
