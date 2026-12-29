import { cn } from 'cn'
import { ChevronDown } from 'lucide-react'
import type { ComponentProps } from 'react'

/** The browser's own list, which phones show best. `className` sizes the control in its surroundings. */
export function Select({ className, ...props }: ComponentProps<'select'>) {
  return (
    <span className={cn('relative inline-block', className)}>
      <select
        {...props}
        className="min-h-(--control-height) w-full appearance-none rounded-(--field-radius) border border-input bg-background py-1 pr-9 pl-(--field-inset)"
      />
      <ChevronDown className="pointer-events-none absolute top-1/2 right-3 size-4 -translate-y-1/2 text-muted-foreground" />
    </span>
  )
}
