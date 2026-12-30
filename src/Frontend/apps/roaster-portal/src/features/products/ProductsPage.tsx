import { zodResolver } from '@hookform/resolvers/zod'
import { ErrorAlert, LoadState } from '@origin/account'
import { ApiConnectionError, ProblemDetailsError } from '@origin/api-client'
import { Button, Field, Input, PageHeader, Panel, Select, Status, Table } from '@origin/ui'
import { useInfiniteQuery, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Plus } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link, useNavigate } from 'react-router'
import { z } from 'zod'
import { api } from '../../shared/api'
import { categoryName, formatTime } from '../../shared/labels'
import { titleField } from './draft-values'
import { availabilityState, fieldErrors, missingItem, productErrors, reviewSummary } from './labels'
import {
  draftQuery,
  optionsQuery,
  productsQuery,
  useLostProducts,
  type ProductSummary,
} from './queries'

export function ProductsPage() {
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])
  const [isCreating, setIsCreating] = useState(false)
  const products = useInfiniteQuery(productsQuery)
  const options = useQuery(optionsQuery)
  const isLost = useLostProducts(products.error ?? options.error)
  // A draft that was saved meanwhile moves to the top, and can then be on two pages.
  const items = isLost
    ? undefined
    : products.data && [
        ...new Map(products.data.pages.flat().map((product) => [product.id, product])).values(),
      ]
  const categories = !isLost && options.data?.canCreate ? options.data.categories : []
  const isOpen = isCreating && categories.length > 0

  return (
    <div className="space-y-4">
      <title>สินค้า | Coffee Collective</title>
      <PageHeader
        title="สินค้า"
        headingRef={heading}
        description="แบบร่างที่เห็นเฉพาะแบรนด์ของคุณ"
        actions={
          categories.length > 0 &&
          !isCreating && (
            <Button onClick={() => setIsCreating(true)}>
              <Plus />
              สร้างแบบร่าง
            </Button>
          )
        }
      />
      <LoadState
        query={{
          ...(products.error ? products : { ...products, error: options.error }),
          data: items,
        }}
        loading="กำลังโหลดสินค้า"
        texts={productErrors}
      />
      {items && (
        <div
          className={
            isOpen ? 'grid items-start gap-4 xl:grid-cols-[minmax(0,1fr)_24rem]' : undefined
          }
        >
          {isOpen && (
            <CreateForm
              categories={categories}
              onCancel={() => {
                setIsCreating(false)
                heading.current?.focus()
              }}
            />
          )}
          <div className="min-w-0 space-y-3 xl:order-first">
            <ProductsTable items={items} />
            {products.hasNextPage && (
              <Button
                variant="quiet"
                loading={products.isFetchingNextPage}
                onClick={() => void products.fetchNextPage()}
              >
                แสดงเพิ่ม
              </Button>
            )}
          </div>
        </div>
      )}
    </div>
  )
}

function ProductsTable({ items }: { items: ProductSummary[] }) {
  return (
    <div className="overflow-clip rounded-plate border">
      {items.length === 0 ? (
        <p className="p-4">ยังไม่มีสินค้า สร้างแบบร่างแรกด้วยชื่อและหมวด แล้วค่อยเพิ่มข้อมูลที่เหลือ</p>
      ) : (
        <Table
          label="สินค้า"
          columns={['ชื่อสินค้า', 'หมวด', 'การตรวจสอบ', 'สถานะขาย', 'ข้อมูล', 'แก้ไขล่าสุด']}
        >
          <Table.Body>
            {items.map((product) => {
              const { id, title, category, availability, missing, updatedAt } = product
              const state = availabilityState(availability)
              const review = reviewSummary(product)
              return (
                <Table.Row key={id}>
                  <Table.Head>
                    <Link
                      to={`/products/${id}`}
                      className="wrap-anywhere underline decoration-input underline-offset-4 after:absolute after:inset-0"
                    >
                      {title}
                    </Link>
                  </Table.Head>
                  <Table.Cell>{categoryName(category)}</Table.Cell>
                  <Table.Cell>
                    <Status tone={review.tone}>{review.name}</Status>
                    {review.note && (
                      <span className="block text-sm text-muted-foreground">{review.note}</span>
                    )}
                  </Table.Cell>
                  <Table.Cell>
                    <Status tone={state.tone}>{state.name}</Status>
                  </Table.Cell>
                  <Table.Cell wide>
                    {missing.length === 0 ? (
                      'ครบแล้ว'
                    ) : (
                      <>
                        ยังขาด {missing.length} รายการ
                        <span className="block text-sm text-muted-foreground">
                          {missing.map((code) => missingItem(code).name).join(', ')}
                        </span>
                      </>
                    )}
                  </Table.Cell>
                  <Table.Cell>{formatTime(updatedAt)}</Table.Cell>
                </Table.Row>
              )
            })}
          </Table.Body>
        </Table>
      )}
    </div>
  )
}

const schema = z.object({
  title: titleField,
  category: z.string().min(1, 'เลือกหมวด'),
})

function CreateForm({ categories, onCancel }: { categories: string[]; onCancel: () => void }) {
  const client = useQueryClient()
  const navigate = useNavigate()
  const { register, handleSubmit, setFocus, setError, formState } = useForm({
    resolver: zodResolver(schema),
    defaultValues: { title: '', category: (categories.length === 1 && categories[0]) || '' },
  })
  useEffect(() => setFocus('title'), [setFocus])

  const create = useMutation({
    mutationFn: (body: z.infer<typeof schema>) => api.post('/api/v1/brand/products', { body }),
    onSuccess: (draft) => {
      client.setQueryData(draftQuery(draft.id).queryKey, draft)
      void navigate(`/products/${draft.id}`)
    },
    onError: async (error) => {
      if (error instanceof ProblemDetailsError)
        for (const field of ['title', 'category'] as const) {
          const code = error.fieldErrors[field]?.[0]?.code
          if (code) setError(field, { message: fieldErrors[code] ?? 'ตรวจสอบช่องนี้' })
        }
      // Without an answer the draft may have been created, and the categories may have changed.
      await Promise.all([
        client.invalidateQueries({ queryKey: productsQuery.queryKey }),
        client.invalidateQueries({ queryKey: optionsQuery.queryKey }),
      ])
    },
  })

  return (
    <Panel title="สร้างแบบร่าง">
      <form
        noValidate
        aria-label="สร้างแบบร่าง"
        className="space-y-4"
        onSubmit={(event) => void handleSubmit((values) => create.mutate(values))(event)}
      >
        <ErrorAlert
          error={create.error}
          texts={productErrors}
          hint={
            create.error instanceof ApiConnectionError
              ? 'แบบร่างอาจถูกสร้างแล้ว ดูในรายการก่อนสร้างอีกครั้ง'
              : undefined
          }
        />
        <Field label="ชื่อสินค้า" error={formState.errors.title?.message}>
          {(control) => <Input {...control} {...register('title')} autoComplete="off" />}
        </Field>
        <Field label="หมวด (เปลี่ยนภายหลังไม่ได้)" error={formState.errors.category?.message}>
          {(control) => (
            <Select {...control} {...register('category')} className="block w-full">
              <option value="">เลือกหมวด</option>
              {categories.map((code) => (
                <option key={code} value={code}>
                  {categoryName(code)}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <div className="flex flex-wrap gap-2">
          <Button type="submit" loading={create.isPending}>
            สร้างและกรอกข้อมูลต่อ
          </Button>
          <Button variant="quiet" onClick={onCancel}>
            ยกเลิก
          </Button>
        </div>
      </form>
    </Panel>
  )
}
