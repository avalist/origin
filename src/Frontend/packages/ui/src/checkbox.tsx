'use client'

import { cn } from 'cn'
import { Check } from 'lucide-react'
import { Checkbox as RadixCheckbox } from 'radix-ui'
import type { ComponentProps, ReactNode, Ref } from 'react'

/** Put it inside a label, so that the text can be pressed too. */
export function Checkbox({ className, ...props }: ComponentProps<typeof RadixCheckbox.Root>) {
  return (
    <RadixCheckbox.Root
      {...props}
      className={cn(
        'grid size-4.5 shrink-0 place-items-center rounded-[0.3125rem] border border-input bg-background text-primary-foreground transition-colors disabled:cursor-not-allowed disabled:opacity-60 data-[state=checked]:border-primary data-[state=checked]:bg-primary',
        className,
      )}
    >
      <RadixCheckbox.Indicator>
        <Check className="size-3.5" strokeWidth={3} />
      </RadixCheckbox.Indicator>
    </RadixCheckbox.Root>
  )
}

/** Choices of which any number can be taken. The value keeps the order of the options. */
export function CheckboxList({
  ref,
  value,
  onChange,
  options,
  className,
}: {
  /** The first choice, to move focus to it. */
  ref?: Ref<HTMLButtonElement>
  value: string[]
  onChange: (value: string[]) => void
  options: { value: string; label: ReactNode; description?: ReactNode }[]
  className?: string
}) {
  return (
    <div className={className}>
      {options.map((option, index) => (
        <label
          key={option.value}
          className={cn(
            'flex min-h-9 gap-2.5 pointer-coarse:min-h-11',
            option.description ? 'items-start py-1.5' : 'items-center',
          )}
        >
          <Checkbox
            ref={index === 0 ? ref : undefined}
            className={option.description ? 'mt-0.5' : undefined}
            checked={value.includes(option.value)}
            onCheckedChange={(checked) =>
              onChange(
                options
                  .map((other) => other.value)
                  .filter((other) =>
                    other === option.value ? checked === true : value.includes(other),
                  ),
              )
            }
          />
          <span className="min-w-0">
            {option.label}
            {option.description && (
              <>
                {' '}
                <span className="block text-sm text-muted-foreground">{option.description}</span>
              </>
            )}
          </span>
        </label>
      ))}
    </div>
  )
}
