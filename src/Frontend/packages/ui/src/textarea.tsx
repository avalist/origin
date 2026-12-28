import { cn } from 'cn'
import type { ComponentProps } from 'react'

export function Textarea({ className, ...props }: ComponentProps<'textarea'>) {
  return (
    <textarea
      rows={3}
      {...props}
      className={cn(
        'w-full rounded-plate border border-input bg-background px-(--field-inset) py-[calc(var(--field-inset)*0.6)] disabled:cursor-not-allowed disabled:opacity-60 aria-invalid:border-2 aria-invalid:border-(--error)',
        className,
      )}
    />
  )
}
