import { LoadState } from '@origin/account'
import { Panel, Status, Table } from '@origin/ui'
import type { UseQueryResult } from '@tanstack/react-query'
import { Link } from 'react-router'
import { formatTime } from '../../shared/labels'
import { listingState, productErrors } from './labels'
import type { Revision } from './queries'
import { revisionOutcome } from './revision-facts'

/** Every version that the brand published, also if it went to review. None of them changes, and each can be opened. */
export function RevisionHistory({
  productId,
  query,
}: {
  productId: string
  query: Pick<UseQueryResult<Revision[]>, 'error' | 'isPending' | 'isFetching' | 'refetch'> & {
    data: Revision[] | undefined
  }
}) {
  const { data, error, isPending } = query
  return (
    <Panel flush title="ประวัติการเผยแพร่">
      {(isPending || error) && (
        <div className="px-4 pb-4">
          <LoadState query={query} loading="กำลังโหลดประวัติ" texts={productErrors} />
        </div>
      )}
      {data && (
        <Table label="ประวัติการเผยแพร่" columns={['ฉบับ', 'สถานะ', 'ส่งเผยแพร่เมื่อ', 'ผล']}>
          <Table.Body>
            {data.map((revision) => {
              const state = listingState(revision.status)
              return (
                <Table.Row key={revision.id}>
                  <Table.Head>
                    <Link
                      to={`/products/${productId}/revisions/${revision.id}`}
                      className="whitespace-nowrap underline decoration-input underline-offset-4 after:absolute after:inset-0"
                    >
                      ฉบับที่ {revision.number}
                    </Link>
                  </Table.Head>
                  <Table.Cell>
                    <Status tone={state.tone}>{state.name}</Status>
                  </Table.Cell>
                  <Table.Cell>{formatTime(revision.submittedAt)}</Table.Cell>
                  <Table.Cell wide>
                    {revisionOutcome(revision).map(([label, value]) => (
                      <span key={label} className="block wrap-anywhere">
                        <span className="text-muted-foreground">{label}</span> {value}
                      </span>
                    ))}
                  </Table.Cell>
                </Table.Row>
              )
            })}
          </Table.Body>
        </Table>
      )}
    </Panel>
  )
}
