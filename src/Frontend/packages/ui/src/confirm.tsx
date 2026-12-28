'use client'

import { useEffect, useRef } from 'react'
import { Button } from './button'

/** Asks again before something that cannot be undone, naming who it affects. */
export function Confirm({
  question,
  action,
  loading,
  onConfirm,
  onCancel,
}: {
  question: string
  action: string
  loading: boolean
  onConfirm: () => void
  onCancel: () => void
}) {
  const text = useRef<HTMLParagraphElement>(null)
  useEffect(() => text.current?.focus(), [])
  return (
    <div
      role="group"
      aria-label={question}
      className="space-y-3 rounded-plate border border-input bg-background p-4"
    >
      <p ref={text} tabIndex={-1} className="font-semibold break-words">
        {question}
      </p>
      <div className="flex flex-wrap gap-3">
        <Button loading={loading} onClick={onConfirm}>
          {action}
        </Button>
        <Button
          variant="quiet"
          onClick={(event) => {
            // This button goes away, so focus returns to the row it belongs to.
            event.currentTarget.closest<HTMLElement>('li, tbody')?.focus()
            onCancel()
          }}
        >
          ยกเลิก
        </Button>
      </div>
    </div>
  )
}
