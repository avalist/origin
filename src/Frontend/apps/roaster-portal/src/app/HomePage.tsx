import { ErrorAlert } from '@origin/account'
import { Button, buttonVariants, Card, Spinner } from '@origin/ui'
import { Link } from 'react-router'
import { PlatformStatus } from '../features/platform-status/PlatformStatus'
import { useAccess } from '../shared/access'
import { rightName, roleName } from '../shared/labels'

export function HomePage() {
  const access = useAccess()
  const { brand, role, rights } = access.data ?? {}

  return (
    <div className="space-y-8">
      <title>พอร์ทัลแบรนด์ | Coffee Collective</title>
      <h1>พอร์ทัลแบรนด์</h1>
      <Card aria-labelledby="brand-heading" className="space-y-4">
        <h2 id="brand-heading">{brand?.name ?? 'แบรนด์ของคุณ'}</h2>
        {access.isError && (
          <>
            <ErrorAlert error={access.error} />
            <Button loading={access.isFetching} onClick={() => void access.refetch()}>
              โหลดข้อมูลแบรนด์อีกครั้ง
            </Button>
          </>
        )}
        {!access.data ? (
          !access.isError && <Spinner>กำลังโหลดข้อมูลแบรนด์</Spinner>
        ) : !brand ? (
          <p>บัญชีนี้ยังไม่อยู่ในแบรนด์ใด หากควรอยู่ ให้ติดต่อเจ้าของแบรนด์หรือผู้ดูแลระบบที่เชิญคุณ</p>
        ) : (
          <>
            <p>บทบาท: {roleName(role!)}</p>
            {rights?.length ? (
              <ul aria-label="สิทธิ์ของคุณ" className="list-disc pl-5">
                {rights.map((right) => (
                  <li key={right}>{rightName(right)}</li>
                ))}
              </ul>
            ) : (
              <p>ยังไม่มีสิทธิ์ ให้เจ้าของแบรนด์เพิ่มสิทธิ์ให้</p>
            )}
            {role === 'owner' && (
              <Link to="/team" className={buttonVariants()}>
                จัดการทีมงาน
              </Link>
            )}
          </>
        )}
      </Card>
      <PlatformStatus />
    </div>
  )
}
