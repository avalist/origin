import { cn } from 'cn'
import type { ComponentProps } from 'react'

/** A problem that needs attention now. Screen readers announce it as soon as it appears. */
export function Alert({ className, children, ...props }: ComponentProps<'div'>) {
  return (
    <div
      {...props}
      role="alert"
      className={cn('flex gap-3 rounded-plate border border-input bg-background p-4', className)}
    >
      <span
        aria-hidden
        className="grid size-6 shrink-0 place-items-center rounded-full bg-foreground text-sm font-semibold text-background"
      >
        !
      </span>
      <div className="min-w-0">{children}</div>
    </div>
  )
}
