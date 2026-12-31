import { CircleCheck } from 'lucide-react'
import type { Ref } from 'react'

/**
 * The result of the last change. Keep it on the page with an empty text while there is nothing to say, so that screen
 * readers announce what is put into it, or move focus to it when it appears.
 */
export const Notice = ({
  children,
  textRef,
}: {
  children: string
  textRef?: Ref<HTMLParagraphElement>
}) => (
  <p
    ref={textRef}
    role="status"
    tabIndex={-1}
    className="flex gap-2 rounded-thumb bg-status-ok-bg font-medium break-words text-status-ok not-empty:px-3 not-empty:py-2"
  >
    {children && (
      <>
        <CircleCheck className="mt-[0.2em] size-4 shrink-0" />
        <span className="min-w-0">{children}</span>
      </>
    )}
  </p>
)
