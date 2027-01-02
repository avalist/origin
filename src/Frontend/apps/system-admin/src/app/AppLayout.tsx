import { ConsoleShell, NavGroup, navLinkClass } from '@origin/ui'
import {
  BellRing,
  CalendarDays,
  ClipboardCheck,
  House,
  Megaphone,
  PackageCheck,
  ScrollText,
  SlidersHorizontal,
  Store,
  Tags,
  TriangleAlert,
} from 'lucide-react'
import type { ReactNode } from 'react'
import { Link, NavLink, Outlet } from 'react-router'
import { useUnreadNotices } from '../features/notices/queries'

export function AppLayout({ account, children }: { account?: ReactNode; children?: ReactNode }) {
  return (
    <ConsoleShell
      brand={
        <Link to="/" className="inline-block leading-snug">
          <span className="block font-semibold">Coffee Collective</span>
          <span className="block text-sm text-muted-foreground">พอร์ทัลผู้ดูแลระบบ</span>
        </Link>
      }
      nav={account && <Menu />}
      menu={
        account && (
          <>
            เมนู <UnreadMark />
          </>
        )
      }
      account={account}
    >
      {children ?? <Outlet />}
    </ConsoleShell>
  )
}

const Menu = () => (
  <>
    <NavLink to="/" end className={navLinkClass}>
      <House />
      หน้าแรก
    </NavLink>
    <NavGroup name="จัดการ">
      <NavLink to="/brands" className={navLinkClass}>
        <Store />
        แบรนด์
      </NavLink>
      <NavLink to="/reviews" className={navLinkClass}>
        <ClipboardCheck />
        รายการรอตรวจสอบ
      </NavLink>
      <NavLink to="/listings" className={navLinkClass}>
        <PackageCheck />
        สินค้า
      </NavLink>
      <NavLink to="/campaigns" className={navLinkClass}>
        <Megaphone />
        แคมเปญ
      </NavLink>
      <NavLink to="/seasons" className={navLinkClass}>
        <CalendarDays />
        เทศกาล
      </NavLink>
      <NavLink to="/taxonomy" className={navLinkClass}>
        <Tags />
        คำที่ใช้กับสินค้า
      </NavLink>
      <NavLink to="/stage-controls" className={navLinkClass}>
        <SlidersHorizontal />
        ควบคุมกิจกรรม
      </NavLink>
    </NavGroup>
    <NavGroup name="ดูแลระบบ">
      <NavLink to="/notices" className={navLinkClass}>
        <BellRing />
        การแจ้งเตือน <UnreadMark />
      </NavLink>
      <NavLink to="/failed-work" className={navLinkClass}>
        <TriangleAlert />
        งานที่ล้มเหลว
      </NavLink>
      <NavLink to="/audit-records" className={navLinkClass}>
        <ScrollText />
        บันทึกการตรวจสอบ
      </NavLink>
    </NavGroup>
  </>
)

/** Only once the operator is signed in, because it asks the server. */
function UnreadMark() {
  const unread = useUnreadNotices()
  return (
    !!unread?.length && (
      <span className="size-2 rounded-full bg-current">
        <span className="sr-only">มีรายการที่ยังไม่ได้อ่าน</span>
      </span>
    )
  )
}
