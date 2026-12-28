import { useId, type ReactNode } from 'react'
import { Label } from './label'

interface ControlProps {
  id: string
  'aria-invalid': true | undefined
  'aria-describedby': string | undefined
}

/** Labels a control and links its error message to it. Spread the given props onto the control. */
export function Field({
  label,
  error,
  children,
}: {
  label: string
  error?: string
  children: (control: ControlProps) => ReactNode
}) {
  const id = useId()
  const errorId = `${id}-error`
  return (
    <div className="space-y-2">
      <Label htmlFor={id}>{label}</Label>
      {children({
        id,
        'aria-invalid': error ? true : undefined,
        'aria-describedby': error ? errorId : undefined,
      })}
      {error && (
        <p id={errorId} className="font-medium text-(--error)">
          <span aria-hidden>! </span>
          {error}
        </p>
      )}
    </div>
  )
}
