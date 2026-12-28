'use client'

import { AlertDialog } from 'radix-ui'
import { useRef, type ReactNode } from 'react'
import { Button } from './button'

/**
 * Interrupts before something that cannot be undone. Everything else stays in the page. Render it all the time and
 * switch `open`, so that focus can return to where it was.
 */
export function ConfirmDialog({
  open,
  title,
  children,
  action,
  cancel = 'ยกเลิก',
  loading = false,
  onConfirm,
  onCancel,
  onClosed,
}: {
  open: boolean
  title: string
  /** What will happen, and an error if it did not work. */
  children: ReactNode
  action: string
  cancel?: string
  loading?: boolean
  onConfirm: () => void
  onCancel: () => void
  /** Moves focus when the dialog closes for another reason than a cancel. */
  onClosed?: () => void
}) {
  const before = useRef<Element>(null)
  const isCancelled = useRef(false)
  return (
    <AlertDialog.Root
      open={open}
      onOpenChange={(next) => {
        if (next || loading) return
        isCancelled.current = true
        onCancel()
      }}
    >
      <AlertDialog.Portal>
        <AlertDialog.Overlay className="fixed inset-0 z-40 bg-foreground/40" />
        <AlertDialog.Content
          onOpenAutoFocus={() => {
            before.current = document.activeElement
            isCancelled.current = false
          }}
          onCloseAutoFocus={(event) => {
            event.preventDefault()
            if (!isCancelled.current && onClosed) onClosed()
            else if (before.current instanceof HTMLElement) before.current.focus()
          }}
          className="fixed top-1/2 left-1/2 z-50 max-h-[calc(100dvh-2rem)] w-[min(30rem,calc(100vw-2rem))] -translate-1/2 space-y-4 overflow-y-auto rounded-plate border bg-background p-5 shadow-[0_1rem_2.5rem_-0.75rem_rgb(44_28_20/0.45)]"
        >
          <AlertDialog.Title className="break-words">{title}</AlertDialog.Title>
          <AlertDialog.Description asChild>
            <div className="space-y-3 break-words">{children}</div>
          </AlertDialog.Description>
          <div className="flex flex-wrap justify-end gap-2">
            <AlertDialog.Cancel asChild>
              <Button variant="quiet">{cancel}</Button>
            </AlertDialog.Cancel>
            {/* Not Radix's own action, which would close the dialog before the answer is known. */}
            <Button loading={loading} onClick={onConfirm}>
              {action}
            </Button>
          </div>
        </AlertDialog.Content>
      </AlertDialog.Portal>
    </AlertDialog.Root>
  )
}
