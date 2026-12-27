import { Alert, Button } from '@origin/ui'

export function CrashPage() {
  return (
    <main className="mx-auto max-w-xl space-y-6 px-5 py-12">
      <Alert>
        <h1 className="text-title">หน้านี้มีปัญหา</h1>
        <p>โหลดหน้าใหม่เพื่อลองอีกครั้ง</p>
      </Alert>
      <Button onClick={() => window.location.reload()}>โหลดหน้าใหม่</Button>
    </main>
  )
}
