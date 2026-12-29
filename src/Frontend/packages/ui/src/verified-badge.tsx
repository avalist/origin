import { BadgeCheck } from 'lucide-react'

/** Says what was checked and when. The wording must not promise more than the check covered, so it is only here. */
export const VerifiedBadge = ({ checkedOn }: { checkedOn: string }) => (
  <div className="mx-4 mb-3 flex gap-2.5 rounded-thumb bg-card px-3 py-2.5">
    <BadgeCheck className="mt-0.5 size-5 shrink-0 text-primary" />
    <div className="min-w-0">
      <p className="font-semibold">ตรวจสอบผู้ขายแล้วเมื่อ {checkedOn}</p>
      <p className="text-sm">
        Coffee Collective ตรวจตัวตน ที่ตั้ง และช่องทางของผู้ขาย ป้ายนี้ไม่ใช่การรับประกันคุณภาพสินค้า การคืนเงิน
        หรือการรับรองจากหน่วยงานราชการ
      </p>
    </div>
  </div>
)
