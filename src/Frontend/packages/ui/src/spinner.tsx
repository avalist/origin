import { cn } from 'cn'
import { LoaderCircle } from 'lucide-react'
import type { ComponentProps } from 'react'

/** Shows that something is loading. The label is always visible, so the state never depends on motion. */
export function Spinner({ className, children, ...props }: ComponentProps<'div'>) {
  return (
    <div {...props} role="status" className={cn('flex items-center gap-2.5', className)}>
      <LoaderCircle className="size-5 shrink-0 text-primary motion-safe:animate-spin" />
      {children}
    </div>
  )
}
