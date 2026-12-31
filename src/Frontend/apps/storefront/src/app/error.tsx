'use client'

import { Alert, Button } from '@origin/ui'
import { PlainPage } from '../shared/PlainPage'

export default function ErrorPage({ error, retry }: { error: unknown; retry: () => void }) {
  // Matches the entry in the server log. Next.js hides the message of a server error from the browser.
  const digest = error instanceof Error && 'digest' in error ? String(error.digest) : undefined

  return (
    <PlainPage>
      <title>หน้านี้มีปัญหา | Coffee Collective</title>
      <Alert>
        <h1 className="text-title">หน้านี้มีปัญหา</h1>
        <p>รอสักครู่แล้วลองอีกครั้ง</p>
        {digest && <p className="text-sm text-muted-foreground">รหัสอ้างอิง {digest}</p>}
      </Alert>
      <Button className="mt-6" onClick={() => retry()}>
        ลองอีกครั้ง
      </Button>
    </PlainPage>
  )
}
