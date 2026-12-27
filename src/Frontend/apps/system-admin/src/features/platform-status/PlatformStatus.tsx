import { ProblemDetailsError } from '@origin/api-client'
import { Alert, Button, Card, Spinner } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { api } from '../../shared/api'

export function PlatformStatus() {
  const status = useQuery({
    queryKey: ['platform-status'],
    queryFn: ({ signal }) => api.get('/api/v1/platform/status', { signal }),
  })

  return (
    <Card aria-labelledby="platform-status-heading" className="space-y-5">
      <h2 id="platform-status-heading">สถานะระบบ</h2>
      {status.isPending ? (
        <Spinner>กำลังตรวจสอบระบบ</Spinner>
      ) : status.isError ? (
        <Alert>
          <p className="font-semibold">ติดต่อระบบไม่ได้</p>
          <p>รอสักครู่แล้วลองอีกครั้ง</p>
          {status.error instanceof ProblemDetailsError && (
            <p className="text-sm text-muted-foreground">รหัสอ้างอิง {status.error.traceId}</p>
          )}
        </Alert>
      ) : (
        <p role="status">เชื่อมต่อระบบได้ (API {status.data.apiVersion})</p>
      )}
      {/* The button stays in place in every state, so keyboard focus is not lost after a retry. */}
      <Button variant="quiet" loading={status.isFetching} onClick={() => void status.refetch()}>
        {status.isError ? 'ลองอีกครั้ง' : 'ตรวจสอบอีกครั้ง'}
      </Button>
    </Card>
  )
}
