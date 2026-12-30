import { ErrorAlert } from '@origin/account'
import { ApiConnectionError } from '@origin/api-client'
import { Button, ConfirmDialog, Facts, Panel, Status } from '@origin/ui'
import { useMutation } from '@tanstack/react-query'
import { Send, Undo2 } from 'lucide-react'
import { useRef, useState, type ReactNode } from 'react'
import { api } from '../../shared/api'
import { lastDay, productErrors, reviewState } from './labels'
import type { Draft, Revision } from './queries'
import { Reason, revisionFacts } from './revision-facts'

const errors: Record<string, string> = {
  ...productErrors,
  product_changed: 'แบบร่างในระบบใหม่กว่าที่เปิดอยู่ จึงยังไม่ได้ส่ง โหลดข้อมูลล่าสุดแล้วตรวจอีกครั้ง',
}

/** Submits and recalls. The page keeps these, because its other actions also clear their errors. */
export function useReviewActions(
  id: string,
  { refresh, onNotice }: { refresh: () => Promise<unknown>; onNotice: (message: string) => void },
) {
  const submit = useMutation({
    mutationFn: (version: number) =>
      api.post('/api/v1/brand/products/{id}/submit', { path: { id }, body: { version } }),
    onMutate: () => onNotice(''),
    onSuccess: ({ number }) => onNotice(`ส่งฉบับที่ ${number} ให้ตรวจสอบแล้ว`),
    // Also after a failure, because someone else may have been first or no answer arrived.
    onSettled: refresh,
  })
  const recall = useMutation({
    mutationFn: ({ id: revisionId }: { id: string; number: number }) =>
      api.post('/api/v1/brand/products/{id}/revisions/{revisionId}/recall', {
        path: { id, revisionId },
      }),
    onMutate: () => onNotice(''),
    onSuccess: (_, { number }) => onNotice(`ดึงฉบับที่ ${number} กลับแล้ว แก้ไขแบบร่างต่อได้`),
    onSettled: refresh,
  })
  return {
    submit,
    recall,
    reset: () => {
      submit.reset()
      recall.reset()
    },
  }
}

type Asked =
  { action: 'submit'; version: number } | { action: 'recall'; id: string; number: number }

/** Where the latest version stands, and the way to submit the draft or take the version back. */
export function ReviewPanel({
  draft,
  revisions,
  actions: { submit, recall },
  canSubmit,
  isDirty,
  isBusy,
  beforeSubmit,
  beforeRecall,
  focusTop,
}: {
  draft: Draft
  /** Not there until the history is loaded. */
  revisions?: Revision[]
  actions: ReturnType<typeof useReviewActions>
  canSubmit: boolean
  isDirty: boolean
  isBusy: boolean
  /** Saves first, and gives the version to submit only if it is complete. */
  beforeSubmit: (then: (version: number) => void) => void
  beforeRecall: () => void
  focusTop: () => void
}) {
  const heading = useRef<HTMLHeadingElement>(null)
  const [asked, setAsked] = useState<Asked>()
  const { review } = draft
  // The draft and the history are two answers, and one of them can be older.
  const latest = revisions?.find(({ id, status }) => id === review?.id && status === review.status)
  // Without the history it is not known whether an approval still counts.
  const state =
    review && (latest || review.status !== 'approved')
      ? reviewState(review.status, latest?.approval)
      : undefined
  const counting = (revisions ?? []).flatMap(({ id, number, approval }) =>
    id !== review?.id && approval?.state === 'valid'
      ? `ฉบับที่ ${number} ถึง ${lastDay(approval.validUntil)}`
      : [],
  )
  const isWaiting = review?.status === 'submitted'
  const error = submit.error ?? recall.error

  const facts: [string, ReactNode][] = []
  if (latest) facts.push(...revisionFacts(latest))
  else if (review) {
    facts.push(['ฉบับ', `ฉบับที่ ${review.number}`])
    if (review.reason) facts.push(['เหตุผลจากผู้ตรวจ', <Reason key="reason" text={review.reason} />])
  }
  if (counting.length > 0) facts.push(['ฉบับก่อนหน้าที่ยังใช้ได้', counting.join(' · ')])
  if (state?.next) facts.push(['ขั้นตอนต่อไป', state.next])

  const close = { onSettled: () => setAsked(undefined) }

  return (
    <Panel
      flush
      title="การตรวจสอบ"
      headingRef={heading}
      aside={
        review ? (
          state && <Status tone={state.tone}>{state.name}</Status>
        ) : (
          <Status tone="idle">ยังไม่ได้ส่ง</Status>
        )
      }
    >
      {error && (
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
      )}
      {review ? (
        <Facts items={facts} />
      ) : (
        <p className="px-4 pt-1 pb-4">
          เมื่อข้อมูลครบแล้ว ส่งแบบร่างให้ผู้ดูแลระบบตรวจสอบได้ ผลอนุมัติยังไม่ทำให้ผู้บริโภคเห็นสินค้านี้
        </p>
      )}
      <div className="flex flex-wrap items-center gap-x-3 gap-y-1 px-4 pb-4">
        {isWaiting ? (
          <Button
            variant="quiet"
            onClick={() => {
              beforeRecall()
              setAsked({ action: 'recall', id: review.id, number: review.number })
            }}
          >
            <Undo2 />
            ดึงกลับมาแก้ไข
          </Button>
        ) : (
          <>
            <Button
              loading={isBusy}
              disabled={!canSubmit}
              onClick={() => beforeSubmit((version) => setAsked({ action: 'submit', version }))}
            >
              <Send />
              {review ? 'ส่งฉบับใหม่ให้ตรวจสอบ' : 'ส่งให้ตรวจสอบ'}
            </Button>
            {isDirty ? (
              <span className="text-sm text-muted-foreground">สิ่งที่แก้ไขไว้จะถูกบันทึกก่อน</span>
            ) : (
              !draft.canSubmit && (
                <span className="text-sm text-muted-foreground">ทำข้อมูลที่ยังขาดให้ครบก่อน จึงจะส่งได้</span>
              )
            )}
          </>
        )}
      </div>
      <ConfirmDialog
        open={!!asked}
        title={
          asked?.action === 'recall' ? `ดึงฉบับที่ ${asked.number} กลับใช่ไหม` : 'ส่งแบบร่างนี้ให้ตรวจสอบใช่ไหม'
        }
        action={asked?.action === 'recall' ? 'ยืนยันดึงกลับ' : 'ยืนยันส่ง'}
        cancel={asked?.action === 'recall' ? 'รอผลต่อ' : 'กลับไปตรวจข้อมูล'}
        loading={submit.isPending || recall.isPending}
        onCancel={() => setAsked(undefined)}
        onConfirm={() => {
          if (asked?.action === 'submit') submit.mutate(asked.version, close)
          else if (asked) recall.mutate(asked, close)
        }}
        onClosed={() => {
          // Losing access takes this part off the page.
          if (heading.current) heading.current.focus()
          else focusTop()
        }}
      >
        <p>
          {asked?.action === 'recall'
            ? 'ฉบับนี้จะไม่ถูกตรวจสอบและยังอยู่ในประวัติ หลังจากนั้นแก้ไขแบบร่างแล้วส่งเป็นฉบับใหม่ได้'
            : 'ผู้ดูแลระบบจะเห็นข้อมูล ราคา และรูปภาพทั้งหมดตามที่บันทึกไว้ ระหว่างรอผลจะแก้ไขแบบร่างไม่ได้ แต่ดึงกลับได้'}
        </p>
      </ConfirmDialog>
    </Panel>
  )
}
