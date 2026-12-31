import type { ReactNode } from 'react'
import { formatTime } from '../../shared/labels'
import { reviewCause } from './labels'
import type { Revision } from './queries'

/** Keeps the lines that an operator wrote. */
export const Reason = ({ text }: { text: string }) => (
  <span className="whitespace-pre-line">{text}</span>
)

/** What became of a version after the brand published it. A review stays here after it ended. */
export function revisionOutcome({
  reviewCause: cause,
  reviewReason,
  reviewAt,
  decidedAt,
  decisionReason,
  unpublishedAt,
}: Revision): [string, ReactNode][] {
  const facts: [string, ReactNode][] = []
  if (cause) facts.push(['สาเหตุที่ตรวจสอบ', reviewCause(cause)])
  if (reviewReason) facts.push(['เหตุผลจากผู้ดูแลระบบ', <Reason key="review" text={reviewReason} />])
  if (reviewAt) facts.push(['เข้าตรวจสอบเมื่อ', formatTime(reviewAt)])
  // Only a refusal has a reason.
  if (decidedAt)
    facts.push([decisionReason ? 'ไม่ผ่านเมื่อ' : 'ผ่านการตรวจสอบเมื่อ', formatTime(decidedAt)])
  if (decisionReason) facts.push(['เหตุผลที่ไม่ผ่าน', <Reason key="decision" text={decisionReason} />])
  if (unpublishedAt) facts.push(['เลิกเผยแพร่เมื่อ', formatTime(unpublishedAt)])
  return facts
}

export const revisionFacts = (revision: Revision): [string, ReactNode][] => [
  ['ฉบับ', `ฉบับที่ ${revision.number} ส่งเผยแพร่เมื่อ ${formatTime(revision.submittedAt)}`],
  ...revisionOutcome(revision),
]
