import { CircleAlert } from 'lucide-react'

/** What is wrong with one control. Point the control's aria-describedby at the id. */
export function FieldError({ id, children }: { id: string; children: string }) {
  return (
    <p id={id} className="flex gap-1.5 font-medium text-(--error)">
      <CircleAlert className="mt-[0.2em] size-4 shrink-0" />
      <span className="min-w-0">{children}</span>
    </p>
  )
}
