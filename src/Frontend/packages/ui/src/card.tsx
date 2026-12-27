import { cn } from 'cn'
import type { ComponentProps } from 'react'

export function Card({ className, ...props }: ComponentProps<'section'>) {
  return <section {...props} className={cn('rounded-panel bg-card p-6 sm:p-8', className)} />
}
