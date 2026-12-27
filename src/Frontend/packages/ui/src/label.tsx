import { cn } from 'cn'
import type { ComponentProps } from 'react'

export function Label({ className, ...props }: ComponentProps<'label'>) {
  return <label {...props} className={cn('block font-medium', className)} />
}
