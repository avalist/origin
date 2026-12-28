import { ConsoleShell, navLinkClass } from '@origin/ui'
import type { ReactNode } from 'react'
import { Link, NavLink, Outlet } from 'react-router'
import { useAccess } from '../shared/access'

export function AppLayout({ account, children }: { account?: ReactNode; children?: ReactNode }) {
  return (
    <ConsoleShell
      brand={
        <Link to="/" className="inline-block leading-snug">
          <span className="block font-semibold">Coffee Collective</span>
          <span className="block text-sm text-muted-foreground">พอร์ทัลแบรนด์</span>
        </Link>
      }
      nav={account && <Menu />}
      account={account}
    >
      {children ?? <Outlet />}
    </ConsoleShell>
  )
}

/** Shows an owner the way to the team. The server decides who may use it. */
function Menu() {
  const access = useAccess()
  return (
    <>
      <NavLink to="/" end className={navLinkClass}>
        หน้าแรก
      </NavLink>
      {access.data?.role === 'owner' && (
        <NavLink to="/team" className={navLinkClass}>
          ทีมงาน
        </NavLink>
      )}
    </>
  )
}
