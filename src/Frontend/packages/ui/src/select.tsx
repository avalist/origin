import { cn } from 'cn'
import type { ComponentProps } from 'react'

export function Select({ className, ...props }: ComponentProps<'select'>) {
  return (
    <select
      {...props}
      className={cn(
        'min-h-(--control-height) rounded-(--field-radius) border border-input bg-background px-(--field-inset)',
        className,
      )}
    />
  )
}
