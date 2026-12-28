import { zodResolver } from '@hookform/resolvers/zod'
import type { components } from '@origin/api-client'
import { Button, Field, Input, PageHeader, Select, Status, Table } from '@origin/ui'
import { useInfiniteQuery, useQueryClient } from '@tanstack/react-query'
import { Fragment, useEffect, useRef, useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link, useSearchParams } from 'react-router'
import { api } from '../../shared/api'
import { LoadState } from '../../shared/LoadState'
import { Facts } from '../../shared/Section'
import { formatTime } from '../../shared/time'
import { filterSchema, readFilters, toQuery, writeFilters, type Filters } from './filters'
import {
  actionCodes,
  actionName,
  fieldName,
  outcomeCodes,
  outcomeName,
  outcomeTone,
  targetTypes,
  thingName,
} from './labels'

type AuditRecord = components['schemas']['AuditRecordResponse']

const auditKey = ['audit-records'] as const

/** The filters are kept in the address, so that a search can be sent to someone or linked to. */
export function AuditRecordsPage() {
  const [params, setParams] = useSearchParams()
  const filters = readFilters(params)
  const search = writeFilters(filters).toString()
  const client = useQueryClient()
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])

  const records = useInfiniteQuery({
    queryKey: [...auditKey, search],
    queryFn: ({ signal, pageParam }) =>
      api.get('/api/v1/admin/audit-records', {
        query: { ...toQuery(filters), Cursor: pageParam },
        signal,
      }),
    initialPageParam: undefined as string | undefined,
    getNextPageParam: (page) => page.nextCursor ?? undefined,
    // Every read is itself recorded, so nothing is read again unless the operator asks for it.
    staleTime: Infinity,
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
  })
  const items = records.data?.pages.flatMap((page) => page.items)

  return (
    <div className="space-y-4">
      <title>บันทึกการตรวจสอบ | Coffee Collective</title>
      <PageHeader
        title="บันทึกการตรวจสอบ"
        headingRef={heading}
        description="การเปิดดูแต่ละครั้งถูกบันทึกไว้ด้วย หน้านี้จึงไม่อัปเดตเอง"
        actions={
          <Button
            variant="quiet"
            loading={records.isFetching && !records.isFetchingNextPage}
            // Starts again from the first page instead of reading every loaded page.
            onClick={() => void client.resetQueries({ queryKey: [...auditKey, search] })}
          >
            โหลดรายการล่าสุด
          </Button>
        }
      />
      <FilterForm
        key={search}
        filters={filters}
        onSearch={(next) => setParams(writeFilters(next))}
      />
      <LoadState query={records} loading="กำลังโหลดบันทึก" />
      {items?.length === 0 && <p>ไม่พบบันทึกที่ตรงกับตัวกรอง</p>}
      {items && items.length > 0 && (
        <div className="overflow-clip rounded-plate border">
          <Table label="บันทึกการตรวจสอบ" columns={['เหตุการณ์', 'เวลา', 'ผู้ทำ', 'สิ่งที่ถูกทำ', 'ผล']}>
            <Table.Body>
              {items.map((record) => (
                <RecordRow key={record.id} record={record} />
              ))}
            </Table.Body>
          </Table>
        </div>
      )}
      {records.hasNextPage && (
        <Button
          variant="quiet"
          size="small"
          loading={records.isFetchingNextPage}
          onClick={() => void records.fetchNextPage()}
        >
          ดูบันทึกก่อนหน้า
        </Button>
      )}
    </div>
  )
}

function FilterForm({
  filters,
  onSearch,
}: {
  filters: Filters
  onSearch: (filters: Partial<Filters>) => void
}) {
  const { register, handleSubmit, formState } = useForm<Filters>({
    resolver: zodResolver(filterSchema),
    defaultValues: filters,
  })
  const isFiltered = Object.values(filters).some(Boolean)
  // A link can hold a code that this page has no name for.
  const withCurrent = (codes: string[], code: string) =>
    code && !codes.includes(code) ? [...codes, code] : codes
  return (
    <form
      noValidate
      role="search"
      aria-label="กรองบันทึก"
      className="grid items-start gap-x-4 gap-y-3 rounded-plate border p-4 sm:grid-cols-2 lg:grid-cols-4"
      onSubmit={(event) => void handleSubmit(onSearch)(event)}
    >
      <Field label="เหตุการณ์">
        {(control) => (
          <Select {...control} {...register('action')} className="w-full">
            <option value="">ทุกเหตุการณ์</option>
            {withCurrent(actionCodes, filters.action).map((code) => (
              <option key={code} value={code}>
                {actionName(code)}
              </option>
            ))}
          </Select>
        )}
      </Field>
      <Field label="ผล">
        {(control) => (
          <Select {...control} {...register('outcome')} className="w-full">
            <option value="">ทุกผล</option>
            {withCurrent(outcomeCodes, filters.outcome).map((code) => (
              <option key={code} value={code}>
                {outcomeName(code)}
              </option>
            ))}
          </Select>
        )}
      </Field>
      <Field label="ตั้งแต่วันที่">
        {(control) => <Input {...control} {...register('from')} type="date" className="w-full" />}
      </Field>
      <Field label="ถึงวันที่" error={formState.errors.to?.message}>
        {(control) => <Input {...control} {...register('to')} type="date" className="w-full" />}
      </Field>
      <Field label="สิ่งที่ถูกทำ">
        {(control) => (
          <Select {...control} {...register('type')} className="w-full">
            <option value="">ทุกประเภท</option>
            {withCurrent(targetTypes, filters.type).map((code) => (
              <option key={code} value={code}>
                {thingName(code)}
              </option>
            ))}
          </Select>
        )}
      </Field>
      <Field label="รหัสของสิ่งที่ถูกทำ">
        {(control) => (
          <Input {...control} {...register('target')} autoComplete="off" className="w-full" />
        )}
      </Field>
      <Field label="รหัสผู้ทำ">
        {(control) => (
          <Input {...control} {...register('actor')} autoComplete="off" className="w-full" />
        )}
      </Field>
      <div className="flex flex-wrap gap-2 sm:self-end">
        <Button type="submit">ค้นหา</Button>
        {isFiltered && (
          <Button variant="quiet" onClick={() => onSearch({})}>
            ล้างตัวกรอง
          </Button>
        )}
      </div>
    </form>
  )
}

/** The end of an id, which is the part that differs between ids made at about the same time. */
const shortId = (id: string) => (/^[0-9a-f-]{36}$/i.test(id) ? `…${id.slice(-8)}` : id)

function RecordRow({ record }: { record: AuditRecord }) {
  const [isOpen, setIsOpen] = useState(false)
  return (
    <Fragment>
      <Table.Row className={isOpen ? 'bg-card' : 'hover:bg-card/60'}>
        <Table.Head>
          <button
            type="button"
            aria-expanded={isOpen}
            onClick={() => setIsOpen(!isOpen)}
            className="text-left break-words underline decoration-input underline-offset-4 after:absolute after:inset-0"
          >
            {actionName(record.action)}
          </button>
        </Table.Head>
        <Table.Cell className="text-muted-foreground">{formatTime(record.occurredAt)}</Table.Cell>
        <Table.Cell className="wrap-anywhere">
          {thingName(record.actorType)}{' '}
          <span className="text-sm text-muted-foreground">{shortId(record.actorId)}</span>
        </Table.Cell>
        <Table.Cell className="wrap-anywhere">
          {thingName(record.targetType)}{' '}
          <span className="text-sm text-muted-foreground">
            {record.targetId && shortId(record.targetId)}
          </span>
        </Table.Cell>
        <Table.Cell>
          <Status tone={outcomeTone(record.outcome)}>{outcomeName(record.outcome)}</Status>
        </Table.Cell>
      </Table.Row>
      {isOpen && (
        <Table.Extra columns={5}>
          <RecordDetails record={record} />
        </Table.Extra>
      )}
    </Fragment>
  )
}

function RecordDetails({ record }: { record: AuditRecord }) {
  const { targetId } = record
  const link = (filters: Partial<Filters>, text: string) => (
    <Link
      to={`/audit-records?${writeFilters(filters)}`}
      className="whitespace-nowrap underline underline-offset-4"
    >
      {text}
    </Link>
  )
  return (
    <div className="mb-2 rounded-thumb border bg-background pt-3">
      <Facts
        items={[
          ...(record.reason ? [['เหตุผล', record.reason] as [string, string]] : []),
          ...readChanges(record.changes).map(
            ({ field, from, to }) =>
              [fieldName(field), `${from ?? 'ไม่มี'} → ${to ?? 'ไม่มี'}`] as [string, string],
          ),
          [
            'ผู้ทำ',
            <span key="actor">
              {thingName(record.actorType)} {record.actorId}{' '}
              {link({ actor: record.actorId }, 'ดูทั้งหมดของผู้ทำนี้')}
            </span>,
          ],
          [
            'สิ่งที่ถูกทำ',
            <span key="target">
              {thingName(record.targetType)} {targetId}{' '}
              {targetId && link({ type: record.targetType, target: targetId }, 'ดูทั้งหมดของรายการนี้')}
            </span>,
          ],
          ...(record.scopeType
            ? [
                ['อยู่ใน', `${thingName(record.scopeType)} ${record.scopeId ?? ''}`] as [
                  string,
                  string,
                ],
              ]
            : []),
          ['รหัสอ้างอิง', record.traceId],
        ]}
      />
    </div>
  )
}

/** The contract leaves the shape open. Each field holds its value before and after. */
function readChanges(changes: unknown) {
  if (typeof changes !== 'object' || changes === null) return []
  return Object.entries(changes).map(([field, change]) => {
    const { from, to } = (change ?? {}) as { from?: string | null; to?: string | null }
    return { field, from, to }
  })
}
