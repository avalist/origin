import type { Metadata } from 'next'
import { HomePage } from '../features/discovery/HomePage'
import { pickLaunches } from '../features/discovery/launches'
import { loadCampaigns } from '../features/discovery/load-campaigns'
import { loadNewest, loadShops, loadTastes } from '../features/discovery/load-products'
import { pickVaried } from '../features/discovery/variety'

export const metadata: Metadata = {
  title: { absolute: 'Coffee Collective' },
  description: 'ค้นพบกาแฟ ชา มัทฉะ และคราฟต์ช็อกโกแลตเปิดตัวใหม่จากแบรนด์อิสระ เลือกจากรสที่ชอบ',
}

// Do not add a cache, loading.tsx or Suspense here. Streamed content stays hidden without JavaScript, and a product can
// be hidden at any moment.
export default async function Page() {
  const now = new Date()
  const [found, newest, campaigns] = await Promise.all([
    loadTastes(),
    loadNewest(now),
    loadCampaigns(),
  ])
  const days = pickLaunches(newest, campaigns.launches, now)
  const { scenes, shops } = pickVaried(found, days, campaigns)
  return (
    <HomePage
      scenes={scenes}
      shops={await loadShops(shops)}
      shopTotal={found.brands.length}
      days={days}
      newest={newest}
      campaigns={campaigns}
    />
  )
}
