import { buttonVariants } from '@origin/ui'
import type { Metadata } from 'next'
import Link from 'next/link'

export const metadata: Metadata = { title: 'ไม่พบหน้านี้' }

export default function NotFoundPage() {
  return (
    <>
      <h1>ไม่พบหน้านี้</h1>
      <p className="mt-4 mb-8">ตรวจสอบที่อยู่ของหน้า หรือกลับไปเริ่มที่หน้าแรก</p>
      <Link href="/" className={buttonVariants()}>
        กลับหน้าแรก
      </Link>
    </>
  )
}
