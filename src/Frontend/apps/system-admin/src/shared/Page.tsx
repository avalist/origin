import { Card } from '@origin/ui'
import { useEffect, useRef, type ReactNode } from 'react'

/** One step of signing in. Focus moves to its heading, so keyboard and screen reader users follow the change. */
export function Page({ title, children }: { title: string; children: ReactNode }) {
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])
  return (
    <div className="mx-auto max-w-md space-y-6">
      <title>{`${title} | Coffee Collective`}</title>
      <h1 ref={heading} tabIndex={-1}>
        {title}
      </h1>
      <Card className="space-y-6">{children}</Card>
    </div>
  )
}
