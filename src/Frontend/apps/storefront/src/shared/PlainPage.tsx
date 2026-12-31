import type { ReactNode } from 'react'

/** The main content of a page without a shop's own layout. The skip link leads to its ID. */
export const PlainPage = ({ children }: { children: ReactNode }) => (
  <main
    id="content"
    tabIndex={-1}
    className="mx-auto w-full max-w-[90rem] px-[clamp(1.25rem,5vw,5rem)] py-12 outline-none"
  >
    {children}
  </main>
)
