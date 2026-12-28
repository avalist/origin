import type { ReactNode, Ref } from 'react'

/** The top of a portal page: its name, its main action and the result of the last change. */
export function PageHeader({
  title,
  headingRef,
  back,
  description,
  actions,
  notice,
}: {
  title: string
  headingRef?: Ref<HTMLHeadingElement>
  back?: ReactNode
  description?: ReactNode
  actions?: ReactNode
  /** Leave it out on a page that changes nothing. Give an empty text while there is nothing to say. */
  notice?: string
}) {
  return (
    <div>
      {back && <div className="mb-1 text-sm">{back}</div>}
      <div className="flex flex-wrap items-center justify-between gap-x-6 gap-y-2">
        <h1 ref={headingRef} tabIndex={-1} className="min-w-0 break-words">
          {title}
        </h1>
        {actions}
      </div>
      {description && <div className="text-muted-foreground">{description}</div>}
      {/* Always present, so that screen readers announce a message put into it. */}
      {notice !== undefined && (
        <p
          role="status"
          className="rounded-thumb bg-status-ok-bg font-medium break-words text-status-ok not-empty:mt-3 not-empty:px-3 not-empty:py-2"
        >
          {notice}
        </p>
      )}
    </div>
  )
}
