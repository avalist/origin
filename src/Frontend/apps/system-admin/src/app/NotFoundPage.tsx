import { buttonVariants } from '@origin/ui'
import { Link } from 'react-router'

export function NotFoundPage() {
  return (
    <>
      <title>ไม่พบหน้านี้ | Coffee Collective</title>
      <h1>ไม่พบหน้านี้</h1>
      <p className="mt-4 mb-8">ตรวจสอบที่อยู่ของหน้า หรือกลับไปเริ่มที่หน้าแรก</p>
      <Link to="/" className={buttonVariants()}>
        กลับหน้าแรก
      </Link>
    </>
  )
}
