import type { components } from '@origin/api-client'
import { formatTime, roleName } from '../../shared/labels'

export function InvitationSummary({
  invitation: { brandName, role, email, expiresAt },
}: {
  invitation: components['schemas']['OpenedInvitationResponse']
}) {
  return (
    <dl className="grid gap-x-4 gap-y-1 sm:grid-cols-[auto_1fr]">
      <dt className="text-muted-foreground">แบรนด์</dt>
      <dd className="font-semibold">{brandName}</dd>
      <dt className="text-muted-foreground">บทบาท</dt>
      <dd>{roleName(role)}</dd>
      <dt className="text-muted-foreground">อีเมลที่เชิญ</dt>
      <dd className="break-all">{email}</dd>
      <dt className="text-muted-foreground">ลิงก์ใช้ได้ถึง</dt>
      <dd>{formatTime(expiresAt)}</dd>
    </dl>
  )
}
