import { ErrorAlert } from '@origin/account'
import { Button, Spinner } from '@origin/ui'

/** What a list shows while it loads or after it could not be loaded. */
export function LoadState({
  query: { data, error, isPending, isFetching, refetch },
  loading,
}: {
  query: {
    data: unknown
    error: Error | null
    isPending: boolean
    isFetching: boolean
    refetch: () => unknown
  }
  loading: string
}) {
  if (isPending) return <Spinner>{loading}</Spinner>
  return (
    error && (
      <div className="space-y-3">
        <ErrorAlert
          error={error}
          hint={data ? 'ข้อมูลด้านล่างเป็นข้อมูลก่อนหน้า และอาจไม่ตรงกับตอนนี้' : undefined}
        />
        <Button variant="quiet" loading={isFetching} onClick={() => void refetch()}>
          ลองอีกครั้ง
        </Button>
      </div>
    )
  )
}
