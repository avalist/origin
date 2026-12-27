import type { ReactNode } from 'react'
import { Link, Outlet } from 'react-router'

export function AppLayout({ account, children }: { account?: ReactNode; children?: ReactNode }) {
  return (
    <div className="mx-auto max-w-5xl px-[clamp(1.25rem,5vw,5rem)]">
      <header className="flex flex-wrap items-center justify-between gap-4 border-b py-5">
        <Link to="/" className="inline-block">
          <span className="block text-xl font-semibold">Coffee Collective</span>
          <span className="block text-sm text-muted-foreground">พอร์ทัลผู้ดูแลระบบ</span>
        </Link>
        {account && <div className="flex flex-wrap items-center gap-4">{account}</div>}
      </header>
      <main className="py-12">{children ?? <Outlet />}</main>
    </div>
  )
}
