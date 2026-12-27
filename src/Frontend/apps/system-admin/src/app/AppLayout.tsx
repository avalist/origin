import { Link, Outlet } from 'react-router'

export function AppLayout() {
  return (
    <div className="mx-auto max-w-5xl px-[clamp(1.25rem,5vw,5rem)]">
      <header className="border-b py-5">
        <Link to="/" className="inline-block">
          <span className="block text-xl font-semibold">Coffee Collective</span>
          <span className="block text-sm text-muted-foreground">พอร์ทัลผู้ดูแลระบบ</span>
        </Link>
      </header>
      <main className="py-12">
        <Outlet />
      </main>
    </div>
  )
}
