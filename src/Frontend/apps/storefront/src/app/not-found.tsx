import { buttonVariants } from '@origin/ui'
import type { Metadata } from 'next'
import { PlainPage } from '../shared/PlainPage'

export const metadata: Metadata = { title: 'ไม่พบหน้านี้' }

export default function NotFoundPage() {
  return (
    <PlainPage>
      <h1>ไม่พบหน้านี้</h1>
      <p className="mt-4 mb-8">ตรวจสอบที่อยู่ของหน้า หรือกลับไปเริ่มที่หน้าแรก</p>
      <a href="/" className={buttonVariants()}>
        กลับหน้าแรก
      </a>
    </PlainPage>
  )
}
