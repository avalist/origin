import { cn } from 'cn'
import { useId, type ReactNode, type Ref } from 'react'

/** One part of a portal page, named by its heading. */
export function Panel({
  title,
  headingRef,
  aside,
  flush = false,
  className,
  children,
}: {
  title: string
  /** To move focus to the heading. */
  headingRef?: Ref<HTMLHeadingElement>
  /** Beside the heading, such as a status or a button. */
  aside?: ReactNode
  /** Lets a table reach the edges. */
  flush?: boolean
  className?: string
  children: ReactNode
}) {
  const id = useId()
  return (
    <section
      aria-labelledby={id}
      className={cn('min-w-0 overflow-clip rounded-plate border bg-background', className)}
    >
      <div className="flex min-h-12 flex-wrap items-center justify-between gap-x-3 gap-y-1 px-4 py-1.5">
        <h2 ref={headingRef} id={id} tabIndex={-1} className="min-w-0 break-words">
          {title}
        </h2>
        {aside}
      </div>
      <div className={flush ? undefined : 'space-y-4 px-4 pt-1 pb-4'}>{children}</div>
    </section>
  )
}
