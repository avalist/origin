import { cn } from 'cn'
import { BadgeCheck } from 'lucide-react'

/** Says what was reviewed and when. The wording must not promise more than the review covered, so it is only here. */
export const VerifiedBadge = ({
  checkedOn,
  className,
}: {
  checkedOn: string
  className?: string
}) => (
  <div className={cn('mx-4 mb-3 flex gap-2.5 rounded-thumb bg-card px-3 py-2.5', className)}>
    <BadgeCheck className="mt-0.5 size-5 shrink-0 text-primary" />
    <div className="min-w-0">
      <p className="font-semibold">ตรวจทานข้อมูลแบรนด์เมื่อ {checkedOn}</p>
      <p className="text-sm">
        Coffee Collective ตรวจทานข้อมูลที่แบรนด์ให้ไว้ แต่ไม่ได้ยืนยันตัวตนหรือที่ตั้งของผู้ขาย
        ป้ายนี้ไม่ใช่การรับประกันคุณภาพสินค้า การคืนเงิน หรือการรับรองจากหน่วยงานราชการ
      </p>
    </div>
  </div>
)
