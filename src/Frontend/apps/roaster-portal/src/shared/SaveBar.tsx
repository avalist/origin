import { ErrorAlert } from '@origin/account'
import { Button, FormActions } from '@origin/ui'
import type { ReactNode } from 'react'

/**
 * The end of a form that replaces a whole draft. It is in view wherever the person is in the form, so that the result
 * of saving is seen.
 */
export function SaveBar({
  stale,
  onLoad,
  error,
  texts,
  note,
  children,
}: {
  /** Why nothing can be saved, once there is a newer draft than the one in the form. */
  stale?: string
  /** Replaces what is in the form with the newer draft. */
  onLoad: () => void
  error: Error | null
  texts: Record<string, string>
  note: string
  children: ReactNode
}) {
  return (
    <div className="sticky bottom-0 overflow-clip rounded-plate border bg-background">
      {stale ? (
        <div
          role="alert"
          className="m-3 flex flex-wrap items-center justify-between gap-2 rounded-thumb bg-status-wait-bg px-3 py-2 text-status-wait"
        >
          <p className="min-w-0">{stale} โหลดข้อมูลล่าสุดก่อน จึงจะบันทึกได้</p>
          <Button variant="quiet" size="small" onClick={onLoad}>
            โหลดข้อมูลล่าสุด
          </Button>
        </div>
      ) : (
        error && (
          <div className="p-3">
            <ErrorAlert error={error} texts={texts} />
          </div>
        )
      )}
      {/* The bar has a line above it, which takes the place of the box's own. */}
      <div className="-mt-px">
        <FormActions note={note}>{children}</FormActions>
      </div>
    </div>
  )
}
