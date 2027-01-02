import { LoadState } from '@origin/account'
import { Button, buttonVariants, Panel, Status, Table } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { Newspaper, Plus, Store } from 'lucide-react'
import { Link } from 'react-router'
import { enforcementQuery, isActive, type Enforcement } from '../../shared/enforcement'
import type { FormPartProps } from '../../shared/form-part'
import { formatTime } from '../../shared/time'
import { actionName, targetNames } from './labels'
import { LiftForm } from './LiftForm'
import { RecordForm } from './RecordForm'

const newAction = 'new'

/** What operators did about a brand, or about one product, and the forms to act. */
export function EnforcementPanel({
  headingRef,
  editing,
  onOpen,
  formProps,
  productId,
}: FormPartProps & { productId?: string }) {
  const { brandId } = formProps
  const query = useQuery(enforcementQuery(brandId))
  const actions = query.data?.filter((action) => !productId || action.productId === productId)
  const lifting = actions?.find(({ id }) => id === editing)

  return (
    <Panel
      flush
      title="มาตรการ"
      headingRef={headingRef}
      aside={
        actions &&
        editing !== newAction && (
          <Button variant="quiet" size="small" onClick={() => onOpen(newAction)}>
            <Plus />
            เพิ่มมาตรการ
          </Button>
        )
      }
    >
      {(query.isPending || query.error) && (
        <div className="px-4 pb-4">
          <LoadState query={query} loading="กำลังโหลดมาตรการ" />
        </div>
      )}
      {actions &&
        (actions.length === 0 ? (
          <p className="px-4 pb-4">ยังไม่เคยมีมาตรการกับ{productId ? 'สินค้านี้' : 'แบรนด์นี้'}</p>
        ) : (
          <Table label="มาตรการ" columns={['มาตรการ', 'สถานะ', 'เหตุผลและหลักฐาน', 'เวลา', '']}>
            <Table.Body>
              {actions.map((action) => (
                <Row
                  key={action.id}
                  action={action}
                  brandId={brandId}
                  isOnProduct={!!productId}
                  onLift={() => onOpen(action.id)}
                />
              ))}
            </Table.Body>
          </Table>
        ))}
      {!productId && (
        <div className="flex flex-wrap gap-2 px-4 py-3">
          <Link
            to={`/brands/${brandId}/storefront`}
            className={buttonVariants({ variant: 'quiet', size: 'small' })}
          >
            <Store />
            ดูหน้าร้านที่เผยแพร่
          </Link>
          <Link
            to={`/brands/${brandId}/updates`}
            className={buttonVariants({ variant: 'quiet', size: 'small' })}
          >
            <Newspaper />
            ดูข่าวจากร้าน
          </Link>
        </div>
      )}
      {actions && editing === newAction && (
        <RecordForm {...formProps} productId={productId} actions={actions} />
      )}
      {lifting && <LiftForm key={lifting.id} {...formProps} action={lifting} />}
    </Panel>
  )
}

function Row({
  action,
  brandId,
  isOnProduct,
  onLift,
}: {
  action: Enforcement
  brandId: string
  /** The page says already which product this is about. */
  isOnProduct: boolean
  onLift: () => void
}) {
  const { kind, target, productId, productTitle, updateText, reason, note } = action
  const { createdAt, createdBy, liftedAt, liftedBy, liftReason } = action
  const name = actionName(action)
  return (
    <Table.Row>
      <Table.Head>
        {name}
        {productId && !isOnProduct ? (
          <Link
            to={`/listings/${brandId}/${productId}`}
            className="block w-fit font-normal wrap-anywhere underline decoration-input underline-offset-4"
          >
            {productTitle}
          </Link>
        ) : (
          kind === 'warning' && (
            <span className="block font-normal">เรื่อง{targetNames[target] ?? target}</span>
          )
        )}
      </Table.Head>
      <Table.Cell>
        {isActive(action) ? (
          <Status tone="stop">มีผลอยู่</Status>
        ) : (
          <Status tone="idle">{liftedAt ? 'ยกเลิกแล้ว' : 'แจ้งแล้ว'}</Status>
        )}
      </Table.Cell>
      <Table.Cell wide className="text-sm wrap-anywhere">
        {updateText && (
          <span className="mb-2 block whitespace-pre-line">ข่าวตอนบันทึก: {updateText}</span>
        )}
        <span className="block whitespace-pre-line">เหตุผล: {reason}</span>
        <span className="mt-2 block whitespace-pre-line text-muted-foreground">
          หลักฐาน (เฉพาะผู้ดูแล): {note}
        </span>
        {liftReason && (
          <span className="mt-2 block whitespace-pre-line">เหตุผลที่ยกเลิก: {liftReason}</span>
        )}
      </Table.Cell>
      <Table.Cell wide className="text-sm wrap-anywhere">
        <span className="block">เริ่ม {formatTime(createdAt)}</span>
        <span className="block text-muted-foreground">โดยผู้ดูแล {createdBy}</span>
        {liftedAt && (
          <>
            <span className="mt-2 block">ยกเลิก {formatTime(liftedAt)}</span>
            <span className="block text-muted-foreground">โดยผู้ดูแล {liftedBy}</span>
          </>
        )}
      </Table.Cell>
      <Table.Cell>
        {isActive(action) && (
          <Button
            variant="quiet"
            size="small"
            aria-label={`ยกเลิกมาตรการ – ${[name, productTitle ?? updateText].filter(Boolean).join(' ')}`}
            onClick={onLift}
          >
            ยกเลิกมาตรการ
          </Button>
        )}
      </Table.Cell>
    </Table.Row>
  )
}
