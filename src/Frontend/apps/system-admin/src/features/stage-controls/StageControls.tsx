import { ErrorAlert } from '@origin/account'
import { Alert, Button, Spinner } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { useEffect, useRef, useState } from 'react'
import { ActivityCard } from './ActivityCard'
import { History } from './History'
import { controlsQuery } from './queries'

const holds: Record<string, string> = {
  on: 'ระบบอยู่ระหว่างการกู้คืน ทุกกิจกรรมถูกระงับ การอนุมัติที่บันทึกตอนนี้จะมีผลเมื่อการกู้คืนสิ้นสุด',
  except_case_access:
    'ระบบอยู่ระหว่างการกู้คืน ใช้ได้เฉพาะช่องทางร้องเรียนและช่องทางอุทธรณ์ที่อนุมัติแล้ว กิจกรรมอื่นถูกระงับ',
}
const unknownHold = 'การตั้งค่าการกู้คืนไม่ถูกต้อง ทุกกิจกรรมจึงถูกระงับ แจ้งผู้ดูแลเซิร์ฟเวอร์'

export function StageControls() {
  const controls = useQuery(controlsQuery)
  const [saved, setSaved] = useState('')
  const [history, setHistory] = useState<string>()
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])
  const { data } = controls

  return (
    <div className="space-y-8">
      <title>ควบคุมกิจกรรม | Coffee Collective</title>
      <div className="space-y-3">
        <h1 ref={heading} tabIndex={-1}>
          ควบคุมกิจกรรม
        </h1>
        <p>กิจกรรมจริงจะทำงานได้เมื่อมีการอนุมัติที่ยังมีผลเท่านั้น</p>
        {/* Always present, so that screen readers announce a message put into it. */}
        <p role="status" className="font-medium">
          {saved}
        </p>
      </div>
      {controls.isError && (
        <div className="space-y-4">
          <ErrorAlert
            error={controls.error}
            hint={data && 'สถานะด้านล่างเป็นข้อมูลก่อนหน้า และอาจไม่ตรงกับตอนนี้'}
          />
          <Button
            variant="quiet"
            loading={controls.isFetching}
            onClick={() => void controls.refetch()}
          >
            ลองอีกครั้ง
          </Button>
        </div>
      )}
      {controls.isPending && <Spinner>กำลังโหลดสถานะกิจกรรม</Spinner>}
      {data && (
        <>
          {data.recoveryHold !== 'off' && (
            <Alert>
              <p className="font-semibold">{holds[data.recoveryHold] ?? unknownHold}</p>
            </Alert>
          )}
          {data.activities.map((control) => (
            <ActivityCard
              key={control.activity}
              control={control}
              controls={data}
              onSaved={setSaved}
              onShowHistory={() => setHistory(control.activity)}
            />
          ))}
          {history && (
            <History
              key={history}
              activity={history}
              brandNames={
                new Map(
                  data.activities.flatMap(({ brands }) =>
                    brands.map(({ brandId, brandName }) => [brandId, brandName]),
                  ),
                )
              }
            />
          )}
        </>
      )}
    </div>
  )
}
