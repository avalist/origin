import { buttonVariants } from '@origin/ui'

/** A list without products, and the one way on. */
export const NothingHere = ({
  children,
  href,
  action,
}: {
  children: string
  href?: string
  action?: string
}) => (
  <div className="space-y-5 rounded-panel bg-card px-[clamp(1.25rem,5vw,5rem)] py-[clamp(2.5rem,6vw,4.5rem)]">
    <p className="text-title">{children}</p>
    {href && (
      <a href={href} className={buttonVariants({ variant: 'quiet' })}>
        {action}
      </a>
    )}
  </div>
)
