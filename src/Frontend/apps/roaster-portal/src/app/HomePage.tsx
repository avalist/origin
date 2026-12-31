import { ErrorAlert } from '@origin/account'
import { Button, PageHeader, Panel, Spinner } from '@origin/ui'
import { Check, LockKeyhole } from 'lucide-react'
import { OwnerEnforcement } from '../features/enforcement/OwnerEnforcement'
import { PlatformStatus } from '../features/platform-status/PlatformStatus'
import { TeamSummary } from '../features/team/TeamSummary'
import { VerificationSummary } from '../features/verification/VerificationSummary'
import { useAccess } from '../shared/access'
import { InactiveNotice } from '../shared/InactiveNotice'
import { isSensitiveRight, rightName, roleName, shortRightName } from '../shared/labels'

export function HomePage() {
  const access = useAccess()
  const { brand, role, rights = [] } = access.data ?? {}

  return (
    <div className="max-w-5xl space-y-4">
      <title>พอร์ทัลแบรนด์ | Coffee Collective</title>
      <PageHeader
        title={brand?.name ?? 'พอร์ทัลแบรนด์'}
        description={role && `บทบาทของคุณ: ${roleName(role)}`}
      />
      {access.isError && (
        <div className="space-y-3">
          <ErrorAlert error={access.error} />
          <Button variant="quiet" loading={access.isFetching} onClick={() => void access.refetch()}>
            โหลดข้อมูลแบรนด์อีกครั้ง
          </Button>
        </div>
      )}
      {access.isPending && <Spinner>กำลังโหลดข้อมูลแบรนด์</Spinner>}
      {access.data && !brand && (
        <Panel title="แบรนด์ของคุณ">
          <p>บัญชีนี้ยังไม่อยู่ในแบรนด์ใด หากควรอยู่ ให้ติดต่อเจ้าของแบรนด์หรือผู้ดูแลระบบที่เชิญคุณ</p>
        </Panel>
      )}
      <InactiveNotice />
      {role === 'owner' && <OwnerEnforcement />}
      <div
        className={
          brand ? 'grid items-start gap-4 lg:grid-cols-2 lg:grid-rows-[auto_auto_1fr]' : undefined
        }
      >
        {role === 'owner' && <VerificationSummary />}
        {role === 'owner' && <TeamSummary />}
        {brand && (
          <Panel
            title="สิทธิ์ของคุณ"
            className={role === 'owner' ? 'lg:col-start-2 lg:row-span-3 lg:row-start-1' : undefined}
          >
            {rights.length ? (
              <ul aria-label="สิทธิ์ของคุณ" className="space-y-2.5">
                {rights.map((right) => (
                  <li key={right} className="flex gap-2.5">
                    {isSensitiveRight(right) ? (
                      <LockKeyhole className="mt-1 size-4 shrink-0 text-primary" />
                    ) : (
                      <Check className="mt-1 size-4 shrink-0 text-primary" />
                    )}
                    <div className="min-w-0">
                      <p className="font-medium">{shortRightName(right)}</p>
                      <p className="text-sm text-muted-foreground">{rightName(right)}</p>
                    </div>
                  </li>
                ))}
              </ul>
            ) : (
              <p>ยังไม่มีสิทธิ์ ให้เจ้าของแบรนด์เพิ่มสิทธิ์ให้</p>
            )}
          </Panel>
        )}
        <PlatformStatus />
      </div>
    </div>
  )
}
