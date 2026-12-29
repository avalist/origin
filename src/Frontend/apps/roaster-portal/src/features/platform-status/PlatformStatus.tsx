import { ProblemDetailsError } from '@origin/api-client'
import { Alert, Button, Panel, Spinner } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { CircleCheck, RefreshCw } from 'lucide-react'
import { api } from '../../shared/api'

export function PlatformStatus() {
  const status = useQuery({
    queryKey: ['platform-status'],
    queryFn: ({ signal }) => api.get('/api/v1/platform/status', { signal }),
  })

  return (
    <Panel
      title="สถานะระบบ"
      aside={
        // The button stays in place in every state, so keyboard focus is not lost after a retry.
        <Button
          variant="quiet"
          size="small"
          loading={status.isFetching}
          onClick={() => void status.refetch()}
        >
          <RefreshCw />
          {status.isError ? 'ลองอีกครั้ง' : 'ตรวจสอบอีกครั้ง'}
        </Button>
      }
    >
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
        <p role="status" className="flex items-center gap-2">
          <CircleCheck className="size-4 shrink-0 text-status-ok" />
          <span>เชื่อมต่อระบบได้ (API {status.data.apiVersion})</span>
        </p>
      )}
    </Panel>
  )
}
