'use client'

import type { VariantProps } from 'class-variance-authority'
import { cn } from 'cn'
import type { ComponentProps } from 'react'
import { buttonVariants } from './button-variants'

type ButtonProps = ComponentProps<'button'> &
  VariantProps<typeof buttonVariants> & {
    /** Blocks repeat presses while work is running. The button stays focusable, so keyboard users keep their place. */
    loading?: boolean
  }

export function Button({
  className,
  variant,
  size,
  loading = false,
  type = 'button',
  onClick,
  ...props
}: ButtonProps) {
  return (
    <button
      {...props}
      type={type}
      aria-busy={loading || undefined}
      aria-disabled={loading || undefined}
      className={cn(buttonVariants({ variant, size }), className)}
      onClick={(event) => {
        // Also stops a form from submitting twice, because Enter presses the submit button.
        if (loading) event.preventDefault()
        else onClick?.(event)
      }}
    />
  )
}
