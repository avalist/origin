import { ErrorAlert } from '@origin/account'
import { Button, Input, PageHeader, Panel, Select, Spinner, Status, Table } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Plus } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { api } from '../../shared/api'
import { formatDay } from '../../shared/time'
import { BrandFields, useBrandForm, type BrandValues } from './BrandForm'
import { LastActive } from './LastActive'
import { categoryName, ownerStateName, ownerStates, ownerStateTone } from './labels'
import { brandsKey, useBrands } from './queries'

export function BrandsPage() {
  const brands = useBrands()
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])
  const [notice, setNotice] = useState('')
  const [registering, setRegistering] = useState(false)
  const [name, setName] = useState('')
  // The home page links to the brands that need attention.
  const [params] = useSearchParams()
  const [ownerState, setOwnerState] = useState(params.get('owner') ?? '')

  const items = brands.data?.pages.flatMap((page) => page.items)
  const totals = brands.data?.pages[0]?.categoryTotals
  const wanted = name.trim().toLowerCase()
  const shown = items?.filter(
    (brand) =>
      brand.name.toLowerCase().includes(wanted) && (!ownerState || brand.ownerState === ownerState),
  )
  const isFiltered = !!wanted || !!ownerState
  const showAll = () => {
    setName('')
    setOwnerState('')
  }
  // The form goes away, so focus returns to the top of the page.
  const close = () => {
    setRegistering(false)
    heading.current?.focus()
  }

  return (
    <div className="space-y-4">
      <title>แบรนด์ | Coffee Collective</title>
      <PageHeader
        title="แบรนด์"
        headingRef={heading}
        notice={notice}
        actions={
          !registering && (
            <Button
              onClick={() => {
                setNotice('')
                setRegistering(true)
              }}
            >
              <Plus />
              ลงทะเบียนแบรนด์
            </Button>
          )
        }
      />
      {brands.isError && (
        <div className="space-y-3">
          <ErrorAlert error={brands.error} />
          <Button variant="quiet" loading={brands.isFetching} onClick={() => void brands.refetch()}>
            ลองอีกครั้ง
          </Button>
        </div>
      )}
      <div
        className={
          registering ? 'grid items-start gap-4 xl:grid-cols-[minmax(0,1fr)_24rem]' : undefined
        }
      >
        {registering && (
          <RegisterBrand
            onCancel={close}
            onSaved={(message) => {
              // Otherwise the new brand could be hidden by what was searched for before.
              showAll()
              setNotice(message)
              close()
            }}
          />
        )}
        <div className="min-w-0 space-y-3 xl:order-first">
          {brands.isPending && <Spinner>กำลังโหลดแบรนด์</Spinner>}
          {items && shown && (
            <>
              <div className="flex flex-wrap items-center gap-x-4 gap-y-2">
                <div role="search" className="flex flex-wrap gap-2 max-sm:w-full">
                  <Input
                    type="search"
                    aria-label="ค้นหาชื่อแบรนด์"
                    placeholder="ค้นหาชื่อแบรนด์"
                    value={name}
                    onChange={(event) => setName(event.target.value)}
                    className="sm:w-60"
                  />
                  <Select
                    aria-label="กรองตามเจ้าของ"
                    value={ownerState}
                    onChange={(event) => setOwnerState(event.target.value)}
                    className="max-sm:w-full"
                  >
                    <option value="">เจ้าของทุกสถานะ</option>
                    {ownerStates.map((state) => (
                      <option key={state} value={state}>
                        {ownerStateName(state)}
                      </option>
                    ))}
                  </Select>
                </div>
                <section aria-label="จำนวนแบรนด์ในแต่ละหมวด" className="text-sm sm:ml-auto">
                  <ul className="flex flex-wrap gap-x-4 gap-y-1">
                    {totals?.map((total) => (
                      <li key={total.category} className="text-muted-foreground">
                        {categoryName(total.category)}{' '}
                        <span className="font-semibold text-foreground">{total.brands}</span>
                      </li>
                    ))}
                  </ul>
                </section>
              </div>
              <div className="overflow-clip rounded-plate border">
                {shown.length > 0 && (
                  <Table
                    label="แบรนด์ทั้งหมด"
                    columns={['ชื่อแบรนด์', 'เจ้าของ', 'หมวดสินค้า', 'ใช้งานล่าสุด', 'ลงทะเบียนเมื่อ']}
                  >
                    <Table.Body>
                      {shown.map((brand) => (
                        <Table.Row key={brand.id} className="hover:bg-card">
                          <Table.Head>
                            <Link
                              to={`/brands/${brand.id}`}
                              className="break-words underline decoration-input underline-offset-4 after:absolute after:inset-0"
                            >
                              {brand.name}
                            </Link>
                          </Table.Head>
                          <Table.Cell>
                            <Status tone={ownerStateTone(brand.ownerState)}>
                              {ownerStateName(brand.ownerState)}
                            </Status>
                          </Table.Cell>
                          <Table.Cell>{brand.categories.map(categoryName).join(' · ')}</Table.Cell>
                          <Table.Cell>
                            <LastActive brand={brand} />
                          </Table.Cell>
                          <Table.Cell className="whitespace-nowrap text-muted-foreground">
                            {formatDay(brand.createdAt)}
                          </Table.Cell>
                        </Table.Row>
                      ))}
                    </Table.Body>
                  </Table>
                )}
                {items.length === 0 && <p className="p-4">ยังไม่มีแบรนด์</p>}
                {items.length > 0 && shown.length === 0 && (
                  <div className="flex flex-wrap items-center gap-3 p-4">
                    <p>ไม่พบแบรนด์ที่ตรงกับการค้นหา</p>
                    <Button variant="quiet" size="small" onClick={showAll}>
                      ล้างการค้นหา
                    </Button>
                  </div>
                )}
              </div>
              <div className="flex flex-wrap items-center gap-3 text-sm text-muted-foreground">
                {items.length > 0 && (
                  <p>
                    {isFiltered
                      ? `พบ ${shown.length} จาก ${items.length} แบรนด์`
                      : `${items.length} แบรนด์`}
                    {/* The server cannot search, so a brand that is not loaded yet cannot be found. */}
                    {brands.hasNextPage && 'ที่โหลดแล้ว ยังมีแบรนด์ที่ไม่ได้โหลด'}
                  </p>
                )}
                {brands.hasNextPage && (
                  <Button
                    variant="quiet"
                    size="small"
                    loading={brands.isFetchingNextPage}
                    onClick={() => void brands.fetchNextPage()}
                  >
                    ดูแบรนด์เพิ่ม
                  </Button>
                )}
              </div>
            </>
          )}
        </div>
      </div>
    </div>
  )
}

function RegisterBrand({
  onSaved,
  onCancel,
}: {
  onSaved: (message: string) => void
  onCancel: () => void
}) {
  const client = useQueryClient()
  const form = useBrandForm()
  const { setFocus } = form
  useEffect(() => setFocus('name'), [setFocus])
  const register = useMutation({
    mutationFn: (body: BrandValues) => api.post('/api/v1/admin/brands', { body }),
    onSuccess: (_, { name }) => onSaved(`ลงทะเบียน ${name} แล้ว`),
    // Without an answer the brand may have been saved, so the list is read again either way.
    // A first read still in flight would be reused, so it is cancelled.
    onSettled: async () => {
      await client.cancelQueries({ queryKey: brandsKey })
      await client.invalidateQueries({ queryKey: brandsKey })
    },
  })

  return (
    <Panel title="ลงทะเบียนแบรนด์">
      <form
        noValidate
        className="space-y-4"
        onSubmit={(event) => void form.handleSubmit((values) => register.mutate(values))(event)}
      >
        <ErrorAlert error={register.error} />
        <BrandFields form={form}>
          <div className="flex flex-wrap gap-2">
            <Button type="submit" loading={register.isPending}>
              ลงทะเบียน
            </Button>
            <Button variant="quiet" onClick={onCancel}>
              ยกเลิก
            </Button>
          </div>
        </BrandFields>
      </form>
    </Panel>
  )
}
