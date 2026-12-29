import { Button, Status, Table } from '@origin/ui'
import { formatTime } from '../../shared/time'
import { submissionState } from './labels'
import type { Submission } from './queries'
import { ApprovalText } from './StatusFacts'

/** Every submitted version with its decision, newest first. Nothing here can be changed. */
export const HistoryTable = ({
  submissions,
  shown,
  onShow,
}: {
  submissions: Submission[]
  shown?: Submission
  onShow: (submission: Submission) => void
}) =>
  submissions.length === 0 ? (
    <p className="px-4 pb-4">ยังไม่มีประวัติ</p>
  ) : (
    <Table label="ประวัติการส่งและผล" columns={['ฉบับ', 'สถานะ', 'ผลและเหตุผล', '']}>
      <Table.Body>
        {submissions.map((submission) => {
          const { id, number, status, submittedAt } = submission
          const state = submissionState(status)
          const isShown = id === shown?.id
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
                <DecisionText submission={submission} />
              </Table.Cell>
              <Table.Cell className="text-right">
                {isShown ? (
                  <span className="text-sm text-muted-foreground">กำลังแสดง</span>
                ) : (
                  <Button
                    variant="quiet"
                    size="small"
                    aria-label={`ดูข้อมูล – ฉบับที่ ${number}`}
                    onClick={() => onShow(submission)}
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

/** Who decided and why. An operator is known here only by an ID, as in the audit records. */
export const DecisionText = ({
  submission: { decidedAt, decidedBy, decisionReason, approval },
}: {
  submission: Submission
}) =>
  decidedAt ? (
    <>
      {decisionReason && <span className="block whitespace-pre-line">เหตุผล: {decisionReason}</span>}
      {approval && <ApprovalText approval={approval} />}
      <span className="block text-muted-foreground">
        บันทึกผลเมื่อ {formatTime(decidedAt)} โดยผู้ดูแล {decidedBy}
      </span>
      {approval?.endedBy && (
        <span className="block text-muted-foreground">สิ้นสุดผลอนุมัติโดยผู้ดูแล {approval.endedBy}</span>
      )}
    </>
  ) : (
    'ยังไม่มีผล'
  )
