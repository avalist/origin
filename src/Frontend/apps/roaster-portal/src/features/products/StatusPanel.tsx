import { ErrorAlert } from '@origin/account'
import { ApiConnectionError } from '@origin/api-client'
import { Button, Facts, Panel, Status } from '@origin/ui'
import { EyeOff, Send } from 'lucide-react'
import type { ReactNode, Ref } from 'react'
import { canUnpublish, listingState, productErrors, reviewCause } from './labels'
import type { Draft, Revision } from './queries'
import { Reason, revisionFacts } from './revision-facts'

const errors: Record<string, string> = {
  ...productErrors,
  product_changed: 'แบบร่างในระบบใหม่กว่าที่เปิดอยู่ จึงยังไม่ได้เผยแพร่ โหลดข้อมูลล่าสุดแล้วตรวจอีกครั้ง',
}

/** Where the latest version stands, and the way to publish the draft or take the product down. */
export function StatusPanel({
  draft,
  revisions,
  headingRef,
  error,
  isHidden,
  canPublish,
  isDirty,
  isBusy,
  onPublish,
  onUnpublish,
}: {
  draft: Draft
  /** Not there until the history is loaded. */
  revisions?: Revision[]
  headingRef: Ref<HTMLHeadingElement>
  error: Error | null
  /** The page says above that this product, or every product, is hidden and why. */
  isHidden: boolean
  canPublish: boolean
  isDirty: boolean
  isBusy: boolean
  onPublish: () => void
  onUnpublish: () => void
}) {
  const { review } = draft
  const state = listingState(review?.status)
  // The draft and the history are two answers, and one of them can be older.
  const latest = revisions?.find(({ id, status }) => id === review?.id && status === review.status)

  const facts: [string, ReactNode][] = []
  if (latest) facts.push(...revisionFacts(latest))
  else if (review) {
    facts.push(['ฉบับ', `ฉบับที่ ${review.number}`])
    if (review.reviewCause) facts.push(['สาเหตุที่ตรวจสอบ', reviewCause(review.reviewCause)])
    if (review.reviewReason)
      facts.push(['เหตุผลจากผู้ดูแลระบบ', <Reason key="review" text={review.reviewReason} />])
    if (review.decisionReason)
      facts.push(['เหตุผลที่ไม่ผ่าน', <Reason key="decision" text={review.decisionReason} />])
  }
  const isChanged = isDirty || differs(draft)
  if (isChanged !== undefined)
    facts.push(['แบบร่าง', isChanged ? 'มีการแก้ไขที่ยังไม่ได้เผยแพร่' : 'ตรงกับฉบับล่าสุด'])
  // A hidden product is not in use, also if its version is published.
  if (state.next && !(isHidden && review?.status === 'published'))
    facts.push(['ขั้นตอนต่อไป', state.next])

  return (
    <Panel
      flush
      title="สถานะการเผยแพร่"
      headingRef={headingRef}
      aside={<Status tone={state.tone}>{state.name}</Status>}
    >
      <ActionError error={error} />
      {review ? (
        <Facts items={facts} />
      ) : (
        <p className="px-4 pt-1 pb-4">
          เมื่อข้อมูลครบแล้วเผยแพร่ได้เลย บางฉบับต้องผ่านการตรวจสอบก่อน ระบบจะบอกผลทันทีหลังกดเผยแพร่
        </p>
      )}
      <div className="flex flex-wrap items-center gap-x-3 gap-y-2 px-4 pb-4">
        <Button loading={isBusy} disabled={!canPublish} onClick={onPublish}>
          <Send />
          {review ? 'เผยแพร่ฉบับใหม่' : 'เผยแพร่'}
        </Button>
        {canUnpublish(review?.status) && (
          <Button variant="quiet" disabled={isBusy} onClick={onUnpublish}>
            <EyeOff />
            เลิกเผยแพร่
          </Button>
        )}
        {isDirty ? (
          <span className="text-sm text-muted-foreground">สิ่งที่แก้ไขไว้จะถูกบันทึกก่อน</span>
        ) : (
          draft.missing.length > 0 && (
            <span className="text-sm text-muted-foreground">ทำข้อมูลที่ยังขาดให้ครบก่อน จึงจะเผยแพร่ได้</span>
          )
        )}
      </div>
    </Panel>
  )
}

/**
 * For a product that can no longer be read, because brand work is paused or the brand lost its approval. The server
 * still lets the brand take it down.
 */
export function UnpublishPanel({
  headingRef,
  error,
  onUnpublish,
}: {
  headingRef: Ref<HTMLHeadingElement>
  error: Error | null
  onUnpublish: () => void
}) {
  return (
    <Panel flush title="เลิกเผยแพร่สินค้านี้" headingRef={headingRef}>
      <ActionError error={error} />
      <div className="space-y-3 px-4 pt-1 pb-4">
        <p>ระหว่างนี้ดูหรือแก้ไขสินค้าไม่ได้ แต่ยังเลิกเผยแพร่ได้</p>
        <Button variant="quiet" onClick={onUnpublish}>
          <EyeOff />
          เลิกเผยแพร่
        </Button>
      </div>
    </Panel>
  )
}

const ActionError = ({ error }: { error: Error | null }) =>
  error && (
    <div className="px-4 pb-3">
      <ErrorAlert
        error={error}
        texts={errors}
        hint={
          error instanceof ApiConnectionError
            ? 'รายการอาจสำเร็จแล้ว ดูสถานะล่าสุดก่อนลองอีกครั้ง'
            : undefined
        }
      />
    </div>
  )

/**
 * Whether the saved draft differs from the latest version, or undefined if the server does not say. It only does for a
 * version that is published or in review.
 */
function differs({ review, canPublish, missing, retiredTerms }: Draft) {
  if (review?.status !== 'published' && review?.status !== 'review') return undefined
  if (canPublish) return true
  if (missing.length === 0) return false
  // A version is always complete, so a part that was emptied is a change. A term can be retired without one.
  return missing.some((code) => !retiredTerms.some(({ field }) => field === code)) || undefined
}
