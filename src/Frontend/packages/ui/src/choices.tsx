import type { ReactNode } from 'react'

/** One of a few, where each has a picture and a name. */
export function Choices<Value extends string>({
  label,
  className,
  value,
  onChange,
  options,
}: {
  label: string
  className: string
  value: Value
  onChange: (value: Value) => void
  options: { value: Value; name: string; icon: ReactNode }[]
}) {
  return (
    <div role="group" aria-label={label} className={`rounded-pill bg-ivory-cream p-1 ${className}`}>
      {options.map((option) => (
        <button
          key={option.value}
          type="button"
          aria-pressed={option.value === value}
          className="flex min-h-8 flex-1 items-center justify-center gap-1.5 rounded-pill px-3.5 whitespace-nowrap hover:bg-foreground/5 aria-pressed:bg-primary aria-pressed:font-medium aria-pressed:text-primary-foreground pointer-coarse:min-h-11 [&_svg]:size-4"
          onClick={() => onChange(option.value)}
        >
          {option.icon}
          {option.name}
        </button>
      ))}
    </div>
  )
}
