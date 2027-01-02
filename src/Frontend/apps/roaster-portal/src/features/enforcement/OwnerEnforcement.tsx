import { LoadState } from '@origin/account'
import type { components } from '@origin/api-client'
import { Panel, Status, Table } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { api } from '../../shared/api'
import { formatTime } from '../../shared/labels'

type Enforcement = components['schemas']['OwnerEnforcementResponse']

const isActive = ({ kind, liftedAt }: Enforcement) => kind !== 'warning' && !liftedAt

const targetNames: Record<string, string> = {
  brand: 'แบรนด์',
  product: 'สินค้า',
  storefront: 'หน้าร้าน',
  update: 'ข่าว',
}

const restrictionNames: Record<string, string> = {
  brand: 'ระงับแบรนด์',
  product: 'ซ่อนสินค้า',
  storefront: 'ซ่อนหน้าร้าน',
  update: 'ซ่อนข่าว',
}

// A value from a newer API is shown as it is, so that it is never hidden.
const actionName = ({ kind, target }: Enforcement) =>
  ({
    warning: `เตือนเรื่อง${targetNames[target] ?? target}`,
    termination: 'ยุติแบรนด์',
    restriction: restrictionNames[target],
  })[kind] ?? `${kind} ${target}`

/** What it means for the owner while it is active. */
const effects: Record<string, string> = {
  brand: 'ข้อมูลและสินค้าทั้งหมดของแบรนด์ถูกซ่อน แก้ข้อมูลยืนยัน ช่องทาง และทีมงานได้ แต่แก้สินค้าและหน้าร้านไม่ได้',
  product: 'สินค้านี้ถูกซ่อน แม้เผยแพร่ฉบับใหม่ก็ยังไม่แสดง',
  storefront: 'หน้าร้านถูกซ่อน แม้เผยแพร่ใหม่ก็ยังไม่แสดง',
  update: 'ข่าวนี้ถูกซ่อนจากผู้ติดตาม แม้แก้ไขก็ยังไม่แสดง',
}

/** What operators did about the brand, for its owner. Most brands have nothing here, so then nothing is shown. */
export function OwnerEnforcement() {
  const query = useQuery({
    queryKey: ['enforcement'],
    queryFn: ({ signal }) => api.get('/api/v1/brand/enforcement', { signal }),
  })
  const actions = query.data ?? []
  if (!query.error && actions.length === 0) return null

  return (
    <Panel flush title="มาตรการจากผู้ดูแลระบบ">
      {query.error && (
        <div className="px-4 pb-4">
          <LoadState query={query} loading="กำลังโหลดมาตรการ" />
        </div>
      )}
      {actions.length > 0 && (
        <>
          <p className="px-4 pb-3 text-muted-foreground">
            เฉพาะผู้ดูแลระบบยกเลิกมาตรการได้ หากมีคำถาม ให้ติดต่อผู้ดูแลระบบ
          </p>
          <Table label="มาตรการจากผู้ดูแลระบบ" columns={['มาตรการ', 'สถานะ', 'เหตุผล', 'เวลา']}>
            <Table.Body>
              {[...actions.filter(isActive), ...actions.filter((action) => !isActive(action))].map(
                (action) => (
                  <Row key={action.id} action={action} />
                ),
              )}
            </Table.Body>
          </Table>
        </>
      )}
    </Panel>
  )
}

function Row({ action }: { action: Enforcement }) {
  const { target, productTitle, updateText, reason, createdAt, liftedAt, liftReason } = action
  return (
    <Table.Row>
      <Table.Head>
        {actionName(action)}
        {productTitle && <span className="block font-normal wrap-anywhere">{productTitle}</span>}
      </Table.Head>
      <Table.Cell>
        {isActive(action) ? (
          <Status tone="stop">มีผลอยู่</Status>
        ) : (
          <Status tone="idle">{liftedAt ? 'ยกเลิกแล้ว' : 'คำเตือน'}</Status>
        )}
      </Table.Cell>
      <Table.Cell wide className="wrap-anywhere">
        {/* As it was when the operator acted, because the brand can edit it afterwards. */}
        {updateText && (
          <span className="mb-2 block whitespace-pre-line text-muted-foreground">
            ข่าว: {updateText}
          </span>
        )}
        <span className="block whitespace-pre-line">{reason}</span>
        {isActive(action) && (
          <span className="mt-1 block text-sm text-muted-foreground">{effects[target]}</span>
        )}
        {liftReason && (
          <span className="mt-1 block text-sm whitespace-pre-line">เหตุผลที่ยกเลิก: {liftReason}</span>
        )}
      </Table.Cell>
      <Table.Cell className="text-sm">
        <span className="block">เริ่ม {formatTime(createdAt)}</span>
        {liftedAt && <span className="block">ยกเลิก {formatTime(liftedAt)}</span>}
      </Table.Cell>
    </Table.Row>
  )
}
