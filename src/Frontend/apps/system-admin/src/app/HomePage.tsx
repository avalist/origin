import { Card } from '@origin/ui'
import { Link } from 'react-router'
import { PlatformStatus } from '../features/platform-status/PlatformStatus'

export function HomePage() {
  return (
    <div className="space-y-8">
      <title>พอร์ทัลผู้ดูแลระบบ | Coffee Collective</title>
      <h1>พอร์ทัลผู้ดูแลระบบ</h1>
      <PlatformStatus />
      <Card aria-labelledby="tools-heading">
        <h2 id="tools-heading">เครื่องมือ</h2>
        <ul className="mt-2 space-y-2">
          <li>
            <Link to="/brands" className="underline">
              แบรนด์
            </Link>
          </li>
          <li>
            <Link to="/stage-controls" className="underline">
              ควบคุมกิจกรรม
            </Link>
          </li>
        </ul>
      </Card>
    </div>
  )
}
