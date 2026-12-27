import { ApiConnectionError, ProblemDetailsError } from '@origin/api-client'
import { Alert, Card } from '@origin/ui'
import { getApi } from '../../shared/api'
import { CheckAgain } from './CheckAgain'

export async function PlatformStatus() {
  const status = await loadStatus()

  return (
    <Card aria-labelledby="platform-status-heading" className="space-y-5">
      <h2 id="platform-status-heading">สถานะระบบ</h2>
      {status.ok ? (
        <p role="status">เชื่อมต่อระบบได้ (API {status.apiVersion})</p>
      ) : (
        <Alert>
          <p className="font-semibold">ติดต่อระบบไม่ได้</p>
          <p>รอสักครู่แล้วลองอีกครั้ง</p>
          {status.traceId && (
            <p className="text-sm text-muted-foreground">รหัสอ้างอิง {status.traceId}</p>
          )}
        </Alert>
      )}
      <CheckAgain>{status.ok ? 'ตรวจสอบอีกครั้ง' : 'ลองอีกครั้ง'}</CheckAgain>
    </Card>
  )
}

async function loadStatus() {
  const api = await getApi()
  try {
    const { apiVersion } = await api.get('/api/v1/platform/status')
    return { ok: true as const, apiVersion }
  } catch (error) {
    const isApiFailure = error instanceof ApiConnectionError || error instanceof ProblemDetailsError
    if (!isApiFailure) throw error
    // The page still renders, so this log is the only sign of the failure on the server.
    console.error('Platform status check failed.', error)
    return {
      ok: false as const,
      traceId: error instanceof ProblemDetailsError ? error.traceId : undefined,
    }
  }
}
