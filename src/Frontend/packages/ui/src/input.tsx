import { cn } from 'cn'
import type { ComponentProps } from 'react'

export function Input({ className, ...props }: ComponentProps<'input'>) {
  return (
    <input
      {...props}
      className={cn(
        'min-h-(--control-height) w-full rounded-(--field-radius) border border-input bg-background placeholder:text-muted-foreground px-(--field-inset) disabled:cursor-not-allowed disabled:opacity-60 aria-invalid:border-2 aria-invalid:border-(--error)',
        className,
      )}
    />
  )
}
