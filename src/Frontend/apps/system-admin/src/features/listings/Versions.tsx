import { Button, Status, Table } from '@origin/ui'
import { formatTime } from '../../shared/time'
import { approvalState, canWithdraw, lastDay, revisionState } from './labels'
import type { Approval, Revision } from './queries'

/** Until when an approval counts, or why it does not. */
function ApprovalText({ approval }: { approval: Approval }) {
  const { name, tone } = approvalState(approval.state)
  return (
    <>
      <span className="flex flex-wrap items-center gap-x-3 gap-y-1">
        <Status tone={tone}>{name}</Status>
        <span>
          {approval.endedAt
            ? `ยกเลิกเมื่อ ${formatTime(approval.endedAt)}`
            : `วันสุดท้าย ${lastDay(approval.validUntil)}`}
        </span>
      </span>
      {approval.state === 'brand_not_eligible' && (
        <span className="block">แบรนด์ไม่มีผลอนุมัติสำหรับหมวดนี้ในตอนนี้ ฉบับนี้จะนับอีกครั้งเมื่อแบรนด์ได้รับอนุมัติ</span>
      )}
      {approval.endReason && (
        <span className="block whitespace-pre-line">เหตุผลที่ยกเลิก: {approval.endReason}</span>
      )}
      {approval.endedBy && (
        <span className="block text-muted-foreground">ยกเลิกโดยผู้ดูแล {approval.endedBy}</span>
      )}
    </>
  )
}

/** What became of a version. People are known here only by an ID, as in the audit records. */
export function OutcomeText({ revision }: { revision: Revision }) {
  const { recalledAt, recalledBy, decidedAt, decidedBy, reason, approval } = revision
  if (recalledAt)
    return (
      <>
        แบรนด์ดึงกลับเมื่อ {formatTime(recalledAt)} โดยบัญชี {recalledBy}
      </>
    )
  if (!decidedAt) return 'ยังไม่มีผล'
  return (
    <>
      {reason && <span className="block whitespace-pre-line">เหตุผล: {reason}</span>}
      {approval && <ApprovalText approval={approval} />}
      <span className="block text-muted-foreground">
        บันทึกผลเมื่อ {formatTime(decidedAt)} โดยผู้ดูแล {decidedBy}
      </span>
    </>
  )
}

/** Each approval stands on its own, so more than one can count. */
export const ApprovalsTable = ({
  revisions,
  onWithdraw,
}: {
  revisions: Revision[]
  onWithdraw: (revision: Revision) => void
}) => (
  <Table label="ฉบับที่เคยอนุมัติ" columns={['ฉบับ', 'ผลอนุมัติ', '']}>
    <Table.Body>
      {revisions.map((revision) => {
        const { id, number, approval } = revision
        return (
          approval && (
            <Table.Row key={id}>
              <Table.Head>ฉบับที่ {number}</Table.Head>
              <Table.Cell wide className="wrap-anywhere">
                <ApprovalText approval={approval} />
              </Table.Cell>
              <Table.Cell className="text-right">
                {canWithdraw(approval) && (
                  <Button
                    variant="quiet"
                    size="small"
                    aria-label={`ยกเลิกผลอนุมัติ – ฉบับที่ ${number}`}
                    onClick={() => onWithdraw(revision)}
                  >
                    ยกเลิกผลอนุมัติ
                  </Button>
                )}
              </Table.Cell>
            </Table.Row>
          )
        )
      })}
    </Table.Body>
  </Table>
)

/** Every submitted version with its outcome, newest first. Nothing here can be changed. */
export const HistoryTable = ({
  revisions,
  shown,
  onShow,
}: {
  revisions: Revision[]
  shown: Revision
  onShow: (revision: Revision) => void
}) => (
  <Table label="ประวัติการส่งและผล" columns={['ฉบับ', 'สถานะ', 'ผลและเหตุผล', '']}>
    <Table.Body>
      {revisions.map((revision) => {
        const { id, number, status, submittedAt } = revision
        const state = revisionState(status)
        const isShown = id === shown.id
        return (
          <Table.Row key={id} className={isShown ? 'bg-card' : undefined}>
            <Table.Head>
              ฉบับที่ {number}
              <span className="block text-sm font-normal text-muted-foreground">
                ส่งเมื่อ {formatTime(submittedAt)}
              </span>
            </Table.Head>
            <Table.Cell>
              <Status tone={state.tone}>{state.name}</Status>
            </Table.Cell>
            <Table.Cell wide className="text-sm wrap-anywhere">
              <OutcomeText revision={revision} />
            </Table.Cell>
            <Table.Cell className="text-right">
              {isShown ? (
                <span className="text-sm text-muted-foreground">กำลังแสดง</span>
              ) : (
                <Button
                  variant="quiet"
                  size="small"
                  aria-label={`ดูข้อมูล – ฉบับที่ ${number}`}
                  onClick={() => onShow(revision)}
                >
                  ดูข้อมูล
                </Button>
              )}
            </Table.Cell>
          </Table.Row>
        )
      })}
    </Table.Body>
  </Table>
)
