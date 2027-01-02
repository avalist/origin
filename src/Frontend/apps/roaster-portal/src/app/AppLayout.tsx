import { ConsoleShell, navLinkClass } from '@origin/ui'
import {
  BadgeCheck,
  House,
  Link2,
  Megaphone,
  Newspaper,
  Package,
  Store,
  UsersRound,
} from 'lucide-react'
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
      menu={account && 'เมนู'}
      account={account}
    >
      {children ?? <Outlet />}
    </ConsoleShell>
  )
}

/** Whose brand and which account is in use. The brand is left out where the header has little room. */
export function AccountName({ email }: { email: string }) {
  const { brand } = useAccess().data ?? {}
  return (
    <div className="min-w-0">
      {brand && <p className="truncate font-medium max-lg:hidden">{brand.name}</p>}
      <p className="truncate text-muted-foreground" title={email}>
        {email}
      </p>
    </div>
  )
}

/** Shows the way to what the role and rights of this person cover. The server decides who may use it. */
function Menu() {
  const access = useAccess()
  return (
    <>
      <NavLink to="/" end className={navLinkClass}>
        <House />
        หน้าแรก
      </NavLink>
      {access.data?.rights.includes('products.manage') && (
        <NavLink to="/products" className={navLinkClass}>
          <Package />
          สินค้า
        </NavLink>
      )}
      {access.data?.rights.includes('storefront.manage') && (
        <>
          <NavLink to="/storefront" className={navLinkClass}>
            <Store />
            หน้าร้าน
          </NavLink>
          <NavLink to="/updates" className={navLinkClass}>
            <Newspaper />
            ข่าวจากร้าน
          </NavLink>
        </>
      )}
      {access.data?.role === 'owner' && (
        <>
          <NavLink to="/verification" className={navLinkClass}>
            <BadgeCheck />
            ยืนยันแบรนด์
          </NavLink>
          <NavLink to="/campaigns" className={navLinkClass}>
            <Megaphone />
            แคมเปญ
          </NavLink>
          <NavLink to="/channels" className={navLinkClass}>
            <Link2 />
            ช่องทาง
          </NavLink>
          <NavLink to="/team" className={navLinkClass}>
            <UsersRound />
            ทีมงาน
          </NavLink>
        </>
      )}
    </>
  )
}
