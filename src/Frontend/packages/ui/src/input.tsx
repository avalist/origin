import { cn } from 'cn'
import type { ComponentProps } from 'react'

export function Input({ className, ...props }: ComponentProps<'input'>) {
  return (
    <input
      {...props}
      className={cn(
        'min-h-12 w-full rounded-pill border border-input bg-background px-5 disabled:cursor-not-allowed disabled:opacity-60 aria-invalid:border-2 aria-invalid:border-foreground',
        className,
      )}
    />
  )
}
