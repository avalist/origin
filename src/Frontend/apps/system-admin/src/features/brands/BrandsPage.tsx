import { ErrorAlert } from '@origin/account'
import { Button, Card, Spinner } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useEffect, useRef, useState } from 'react'
import { Link } from 'react-router'
import { api } from '../../shared/api'
import { BrandFields, useBrandForm, type BrandValues } from './BrandForm'
import { categoryName, ownerStateName } from './labels'
import { brandsKey, useBrands } from './queries'

export function BrandsPage() {
  const brands = useBrands()
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])
  const items = brands.data?.pages.flatMap((page) => page.items)
  const totals = brands.data?.pages[0]?.categoryTotals

  return (
    <div className="space-y-8">
      <title>แบรนด์ | Coffee Collective</title>
      <h1 ref={heading} tabIndex={-1}>
        แบรนด์
      </h1>
      {brands.isError && (
        <div className="space-y-4">
          <ErrorAlert error={brands.error} />
          <Button variant="quiet" loading={brands.isFetching} onClick={() => void brands.refetch()}>
            ลองอีกครั้ง
          </Button>
        </div>
      )}
      {brands.isPending && <Spinner>กำลังโหลดแบรนด์</Spinner>}
      {items && (
        <>
          <Card aria-labelledby="totals-heading">
            <h2 id="totals-heading">จำนวนแบรนด์ในแต่ละหมวด</h2>
            <ul className="mt-2 flex flex-wrap gap-x-6 gap-y-2">
              {totals?.map((total) => (
                <li key={total.category}>
                  {categoryName(total.category)} {total.brands}
                </li>
              ))}
            </ul>
          </Card>
          <Card aria-labelledby="list-heading" className="space-y-4">
            <h2 id="list-heading">แบรนด์ทั้งหมด</h2>
            {items.length === 0 && <p>ยังไม่มีแบรนด์</p>}
            <ul className="space-y-4">
              {items.map((brand) => (
                <li key={brand.id} className="space-y-1 border-t pt-4">
                  <Link to={`/brands/${brand.id}`} className="font-semibold break-all underline">
                    {brand.name}
                  </Link>
                  <p>{ownerStateName(brand.ownerState)}</p>
                  <p className="text-sm text-muted-foreground">
                    {brand.categories.map(categoryName).join(' · ')}
                  </p>
                </li>
              ))}
            </ul>
            {brands.hasNextPage && (
              <Button
                variant="quiet"
                loading={brands.isFetchingNextPage}
                onClick={() => void brands.fetchNextPage()}
              >
                ดูแบรนด์เพิ่ม
              </Button>
            )}
          </Card>
        </>
      )}
      <RegisterBrand />
    </div>
  )
}

function RegisterBrand() {
  const client = useQueryClient()
  const form = useBrandForm()
  const [saved, setSaved] = useState('')
  const register = useMutation({
    mutationFn: (body: BrandValues) => api.post('/api/v1/admin/brands', { body }),
    onMutate: () => setSaved(''),
    onSuccess: (_, { name }) => {
      form.reset()
      setSaved(`ลงทะเบียน ${name} แล้ว`)
    },
    // Without an answer the brand may have been saved, so the list is read again either way.
    // A first read still in flight would be reused, so it is cancelled.
    onSettled: async () => {
      await client.cancelQueries({ queryKey: brandsKey })
      await client.invalidateQueries({ queryKey: brandsKey })
    },
  })

  return (
    <Card aria-labelledby="register-heading">
      <form
        noValidate
        className="space-y-4"
        onSubmit={(event) => void form.handleSubmit((values) => register.mutate(values))(event)}
      >
        <h2 id="register-heading">ลงทะเบียนแบรนด์</h2>
        {/* Always present, so that screen readers announce a message put into it. */}
        <p role="status" className="font-medium break-all">
          {saved}
        </p>
        <ErrorAlert error={register.error} />
        <BrandFields form={form}>
          <Button type="submit" loading={register.isPending}>
            ลงทะเบียน
          </Button>
        </BrandFields>
      </form>
    </Card>
  )
}
