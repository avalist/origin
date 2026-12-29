import { cn } from 'cn'
import { CircleAlert } from 'lucide-react'
import type { ComponentProps } from 'react'

/** A problem that needs attention now. Screen readers announce it as soon as it appears. */
export function Alert({ className, children, ...props }: ComponentProps<'div'>) {
  return (
    <div
      {...props}
      role="alert"
      className={cn('flex gap-3 rounded-plate border border-input bg-background p-4', className)}
    >
      <CircleAlert className="mt-[0.15em] size-5 shrink-0 text-(--error)" />
      <div className="min-w-0">{children}</div>
    </div>
  )
}
