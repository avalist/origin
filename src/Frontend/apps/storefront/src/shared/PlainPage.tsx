import type { ReactNode } from 'react'

/** The main content of a page without a shop's own layout. The skip link leads to its ID. */
export const PlainPage = ({ children }: { children: ReactNode }) => (
  <main
    id="content"
    tabIndex={-1}
    className="mx-auto w-full max-w-[120rem] px-(--gut) pt-6 pb-24 outline-none"
  >
    {children}
  </main>
)
