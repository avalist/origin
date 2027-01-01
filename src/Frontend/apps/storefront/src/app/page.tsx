import type { Metadata } from 'next'
import { HomePage } from '../features/discovery/HomePage'
import { loadHome, loadNewest } from '../features/discovery/load-products'

export const metadata: Metadata = {
  title: { absolute: 'Coffee Collective' },
  description: 'เลือกกาแฟ ชา มัทฉะ และคราฟต์ช็อกโกแลตจากรสที่ชอบ',
}

// Do not add a cache, loading.tsx or Suspense here. Streamed content stays hidden without JavaScript, and a product can
// be hidden at any moment.
export default async function Page() {
  const [home, newest] = await Promise.all([loadHome(), loadNewest(4)])
  return <HomePage {...home} newest={newest} />
}
