'use client'

import { cn } from 'cn'
import { useId, useState, type ReactNode } from 'react'
import { buttonVariants } from './button-variants'

/** For a router link in the menu. The router marks the current page with aria-current. */
export const navLinkClass =
  'flex min-h-9 items-center gap-2.5 rounded-thumb px-3 whitespace-nowrap hover:bg-foreground/5 aria-[current=page]:bg-primary aria-[current=page]:font-medium aria-[current=page]:text-primary-foreground pointer-coarse:min-h-11 [&_svg]:size-4 [&_svg]:shrink-0'

/** Links of the menu that belong together, under a name. */
export function NavGroup({ name, children }: { name: string; children: ReactNode }) {
  const id = useId()
  return (
    <div role="group" aria-labelledby={id} className="flex flex-col gap-1">
      <p id={id} className="px-3 pt-3 text-sm text-muted-foreground">
        {name}
      </p>
      {children}
    </div>
  )
}

/** The frame of a portal: a menu at the side, or on top of a narrow screen. Without a menu it only shows the name. */
export function ConsoleShell({
  brand,
  nav,
  menu,
  account,
  children,
}: {
  brand: ReactNode
  nav?: ReactNode
  /** Names a button that opens the menu on a narrow screen. Leave it out for a menu that fits in one line. */
  menu?: ReactNode
  account?: ReactNode
  children: ReactNode
}) {
  const navId = useId()
  const [isOpen, setIsOpen] = useState(false)
  if (!nav) {
    return (
      <>
        <header className="border-b bg-card px-4 py-3 sm:px-6">{brand}</header>
        <main className="px-4 py-10">{children}</main>
      </>
    )
  }
  return (
    <div className="lg:grid lg:grid-cols-[13rem_minmax(0,1fr)]">
      <header className="flex flex-wrap items-center gap-x-4 gap-y-2 border-b bg-card px-4 py-3 lg:sticky lg:top-0 lg:h-dvh lg:flex-col lg:flex-nowrap lg:items-stretch lg:gap-5 lg:border-r lg:border-b-0 lg:px-3 lg:py-4">
        <div className="lg:px-3">{brand}</div>
        <nav
          id={navId}
          aria-label="เมนูหลัก"
          // The page behind a chosen link takes over the screen.
          onClick={(event) => {
            if (event.target instanceof Element && event.target.closest('a')) setIsOpen(false)
          }}
          className={cn(
            'flex gap-1 overflow-x-auto max-lg:order-last max-lg:w-full lg:flex-1 lg:flex-col',
            menu && 'flex-col',
            menu && !isOpen && 'max-lg:hidden',
          )}
        >
          {nav}
        </nav>
        <div className="flex min-w-0 items-center gap-3 text-sm max-lg:flex-1 max-lg:justify-end lg:flex-col lg:items-stretch lg:border-t lg:px-3 lg:pt-3">
          {account}
        </div>
        {menu && (
          <button
            type="button"
            aria-expanded={isOpen}
            aria-controls={navId}
            onClick={() => setIsOpen(!isOpen)}
            className={cn(buttonVariants({ variant: 'quiet' }), 'lg:hidden')}
          >
            {menu}
          </button>
        )}
      </header>
      <main className="min-w-0 px-4 py-5 lg:px-6">{children}</main>
    </div>
  )
}
