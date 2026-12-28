import { cn } from 'cn'
import type { ComponentProps, ReactNode } from 'react'

/**
 * Records in rows, for the portals. In a narrow space each row becomes a block, which would drop the table's meaning
 * in some browsers, so the roles are stated. Give rows and cells theirs with `Table.Row`, `Table.Head` and `Table.Cell`.
 */
export function Table({
  label,
  columns,
  children,
}: {
  label: string
  /** An empty name is read out as the actions of the row. */
  columns: string[]
  children: ReactNode
}) {
  return (
    <div className="@container relative overflow-x-auto">
      <table role="table" aria-label={label} className="console-table">
        <thead role="rowgroup">
          <tr role="row">
            {columns.map((column) => (
              <th key={column} role="columnheader" scope="col">
                {column || <span className="sr-only">คำสั่ง</span>}
              </th>
            ))}
          </tr>
        </thead>
        {children}
      </table>
    </div>
  )
}

Table.Body = (props: ComponentProps<'tbody'>) => <tbody role="rowgroup" {...props} />
Table.Row = ({ className, ...props }: ComponentProps<'tr'>) => (
  <tr role="row" {...props} className={cn('relative', className)} />
)
/** Names the row. */
Table.Head = (props: ComponentProps<'th'>) => <th role="rowheader" scope="row" {...props} />
Table.Cell = ({ wide, ...props }: ComponentProps<'td'> & { wide?: boolean }) => (
  <td role="cell" data-wide={wide || undefined} {...props} />
)
/** A question or form under the row it belongs to. */
Table.Extra = ({ columns, children }: { columns: number; children: ReactNode }) => (
  <tr role="row" data-part>
    <td role="cell" data-wide colSpan={columns}>
      {children}
    </td>
  </tr>
)
