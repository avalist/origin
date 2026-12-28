import { Button, Spinner, Table } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { activityName } from './labels'
import { controlsQuery } from './queries'
import { TargetStatus } from './TargetStatus'

/** What one brand may do now. It is changed on the page of the activities, not here. */
export function BrandActivities({ brandId }: { brandId: string }) {
  const controls = useQuery(controlsQuery)
  const { data } = controls
  return (
    <>
      {controls.isPending && (
        <div className="px-4 pb-4">
          <Spinner>กำลังโหลดสถานะกิจกรรม</Spinner>
        </div>
      )}
      {controls.isError && (
        <div className="flex flex-wrap items-center gap-3 px-4 pb-4">
          <p>{data ? 'อัปเดตสถานะกิจกรรมไม่ได้ ข้อมูลด้านล่างอาจไม่ตรงกับตอนนี้' : 'โหลดสถานะกิจกรรมไม่ได้'}</p>
          <Button
            variant="quiet"
            size="small"
            loading={controls.isFetching}
            onClick={() => void controls.refetch()}
          >
            โหลดสถานะอีกครั้ง
          </Button>
        </div>
      )}
      {data && (
        <>
          {data.recoveryHold !== 'off' && (
            <p className="px-4 pb-3 font-medium">
              กิจกรรมถูกระงับจากการกู้คืนระบบ สถานะด้านล่างจะมีผลเมื่อการระงับสิ้นสุด
            </p>
          )}
          <Table label="กิจกรรมของแบรนด์" columns={['กิจกรรม', 'สถานะ', 'กำหนดจาก']}>
            <Table.Body>
              {data.activities
                .filter(({ hasBrandScope }) => hasBrandScope)
                .map((control) => {
                  // The server has already combined the brand's own record with the one of the whole activity.
                  const own = control.brands.find((brand) => brand.brandId === brandId)
                  return (
                    <Table.Row key={control.activity} className="hover:bg-card">
                      <Table.Head>
                        <Link
                          to={`/stage-controls/${control.activity}?brand=${brandId}`}
                          className="underline decoration-input underline-offset-4 after:absolute after:inset-0"
                        >
                          {activityName(control.activity)}
                        </Link>
                      </Table.Head>
                      <Table.Cell>
                        <TargetStatus status={(own ?? control).status} />
                      </Table.Cell>
                      <Table.Cell className="text-muted-foreground">
                        {own ? 'กิจกรรมและแบรนด์นี้' : 'ทั้งกิจกรรม'}
                      </Table.Cell>
                    </Table.Row>
                  )
                })}
            </Table.Body>
          </Table>
        </>
      )}
    </>
  )
}
