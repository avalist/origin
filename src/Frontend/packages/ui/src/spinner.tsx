import { cn } from 'cn'
import type { ComponentProps } from 'react'

/** Shows that something is loading. The label is always visible, so the state never depends on motion. */
export function Spinner({ className, children, ...props }: ComponentProps<'div'>) {
  return (
    <div {...props} role="status" className={cn('flex items-center gap-3', className)}>
      <span
        aria-hidden
        className="size-5 shrink-0 rounded-full border-2 border-border border-t-primary motion-safe:animate-spin"
      />
      {children}
    </div>
  )
}
