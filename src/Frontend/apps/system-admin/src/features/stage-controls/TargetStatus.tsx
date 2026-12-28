import { Status } from '@origin/ui'
import { statusName, statusTone } from './labels'

export const TargetStatus = ({ status }: { status: string }) => (
  <Status tone={statusTone(status)}>
    <span className="sr-only">สถานะ: </span>
    {statusName(status)}
  </Status>
)
