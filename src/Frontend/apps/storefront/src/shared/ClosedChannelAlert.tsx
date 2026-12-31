import { Alert } from '@origin/ui'

/** For a visitor who comes back from a link out that is no longer allowed. */
export const ClosedChannelAlert = () => (
  <Alert>
    <p className="font-semibold">ช่องทางนี้ใช้ไม่ได้ในตอนนี้</p>
    <p>ดูช่องทางอื่นของร้านในหน้านี้ หรือกลับมาใหม่ภายหลัง</p>
  </Alert>
)
