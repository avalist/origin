import { ErrorAlert } from '@origin/account'
import { Button, buttonVariants, PageHeader, Panel, Spinner } from '@origin/ui'
import { Link } from 'react-router'
import { PlatformStatus } from '../features/platform-status/PlatformStatus'
import { useAccess } from '../shared/access'
import { rightName, roleName } from '../shared/labels'

export function HomePage() {
  const access = useAccess()
  const { brand, role, rights } = access.data ?? {}

  return (
    <div className="max-w-4xl space-y-4">
      <title>พอร์ทัลแบรนด์ | Coffee Collective</title>
      <PageHeader title="พอร์ทัลแบรนด์" />
      <Panel
        title={brand?.name ?? 'แบรนด์ของคุณ'}
        aside={
          role === 'owner' && (
            <Link to="/team" className={buttonVariants({ variant: 'quiet', size: 'small' })}>
              จัดการทีมงาน
            </Link>
          )
        }
      >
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
          <dl className="grid gap-x-4 gap-y-1.5 sm:grid-cols-[9rem_minmax(0,1fr)]">
            <dt className="text-muted-foreground">บทบาท</dt>
            <dd>{roleName(role!)}</dd>
            <dt className="text-muted-foreground">สิทธิ์ของคุณ</dt>
            <dd>
              {rights?.length ? (
                <ul aria-label="สิทธิ์ของคุณ">
                  {rights.map((right) => (
                    <li key={right}>{rightName(right)}</li>
                  ))}
                </ul>
              ) : (
                'ยังไม่มีสิทธิ์ ให้เจ้าของแบรนด์เพิ่มสิทธิ์ให้'
              )}
            </dd>
          </dl>
        )}
      </Panel>
      <PlatformStatus />
    </div>
  )
}
