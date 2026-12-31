import { Card } from '@origin/ui'
import { PlatformStatus } from '../features/platform-status/PlatformStatus'
import { PlainPage } from '../shared/PlainPage'

// Do not add loading.tsx or Suspense around main content. Streamed content stays hidden without JavaScript.
export default function HomePage() {
  return (
    <PlainPage>
      <div className="space-y-8">
        <h1>หน้าร้าน</h1>
        <PlatformStatus />
        <Card aria-labelledby="coffees-heading">
          <h2 id="coffees-heading">กาแฟ</h2>
          <p className="mt-2">ยังไม่มีกาแฟให้เลือก</p>
        </Card>
      </div>
    </PlainPage>
  )
}
