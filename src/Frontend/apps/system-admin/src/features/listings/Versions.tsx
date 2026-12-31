import { Button, Status, Table } from '@origin/ui'
import { formatTime } from '../../shared/time'
import { reviewCauseName, revisionState } from './labels'
import type { Revision } from './queries'

const Reason = ({ children }: { children: string }) => (
  <span className="block whitespace-pre-line">เหตุผล: {children}</span>
)

/** What happened to a version after it was published. People are known here only by an ID, as in the audit records. */
export function OutcomeText({ revision }: { revision: Revision }) {
  const { reviewCause, reviewReason, reviewBy, reviewAt } = revision
  const { decidedAt, decidedBy, decisionReason, passedAt, unpublishedAt, unpublishedBy } = revision
  if (!reviewCause && !decidedAt && !passedAt && !unpublishedAt) return 'ไม่เคยเข้าตรวจสอบ'
  return (
    <span className="block space-y-2">
      {/* A new review clears the decision before it, but not the time of the first pass. */}
      {passedAt && passedAt !== decidedAt && (
        <span className="block">ผ่านการตรวจสอบครั้งแรกเมื่อ {formatTime(passedAt)}</span>
      )}
      {reviewCause && (
        <span className="block">
          เข้าตรวจสอบ{reviewAt && `เมื่อ ${formatTime(reviewAt)}`}: {reviewCauseName(reviewCause)}
          {reviewReason && <Reason>{reviewReason}</Reason>}
          {reviewBy && <span className="block text-muted-foreground">โดยผู้ดูแล {reviewBy}</span>}
        </span>
      )}
      {decidedAt && (
        <span className="block">
          {/* Only a refusal has a reason. */}
          {decisionReason ? 'ไม่ผ่าน' : 'ผ่าน'}เมื่อ {formatTime(decidedAt)}
          {decisionReason && <Reason>{decisionReason}</Reason>}
          <span className="block text-muted-foreground">โดยผู้ดูแล {decidedBy}</span>
        </span>
      )}
      {unpublishedAt && (
        <span className="block">
          แบรนด์เลิกเผยแพร่เมื่อ {formatTime(unpublishedAt)}
          <span className="block text-muted-foreground">โดยบัญชี {unpublishedBy}</span>
        </span>
      )}
    </span>
  )
}

/** Every version with what became of it, newest first. Nothing here can be changed. */
export const HistoryTable = ({
  revisions,
  shown,
  onShow,
}: {
  revisions: Revision[]
  shown: Revision
  onShow: (revision: Revision) => void
}) => (
  <Table label="ประวัติฉบับและผล" columns={['ฉบับ', 'สถานะ', 'การตรวจสอบและเหตุผล', '']}>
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
                ส่งเผยแพร่เมื่อ {formatTime(submittedAt)}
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
