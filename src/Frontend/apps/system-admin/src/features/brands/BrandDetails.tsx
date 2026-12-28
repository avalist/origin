import { ErrorAlert } from '@origin/account'
import { ProblemDetailsError } from '@origin/api-client'
import { Button, Card } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useEffect, useRef, useState } from 'react'
import { api } from '../../shared/api'
import { BrandFields, useBrandForm, type BrandValues } from './BrandForm'
import { categoryName } from './labels'
import { brandQuery, brandsKey, type BrandDetail } from './queries'

export function BrandDetails({
  brand,
  onSaved,
}: {
  brand: BrandDetail
  onSaved: (message: string) => void
}) {
  const [editing, setEditing] = useState(false)
  const heading = useRef<HTMLHeadingElement>(null)
  const close = () => {
    setEditing(false)
    heading.current?.focus()
  }

  return (
    <Card aria-labelledby="details-heading" className="space-y-4">
      <h2 ref={heading} id="details-heading" tabIndex={-1}>
        รายละเอียด
      </h2>
      {editing ? (
        <EditBrand
          brand={brand}
          onCancel={close}
          onSaved={(message) => {
            setEditing(false)
            onSaved(message)
          }}
        />
      ) : (
        <>
          <dl className="space-y-2">
            <div>
              <dt className="text-muted-foreground">หมวดสินค้า</dt>
              <dd>{brand.categories.map(categoryName).join(' · ')}</dd>
            </div>
            <div>
              <dt className="text-muted-foreground">รหัสแบรนด์ (ใช้ในหน้าควบคุมกิจกรรม)</dt>
              <dd className="break-all">{brand.id}</dd>
            </div>
          </dl>
          <Button variant="quiet" onClick={() => setEditing(true)}>
            แก้ไขรายละเอียด
          </Button>
        </>
      )}
    </Card>
  )
}

function EditBrand({
  brand,
  onSaved,
  onCancel,
}: {
  brand: BrandDetail
  onSaved: (message: string) => void
  onCancel: () => void
}) {
  const client = useQueryClient()
  const form = useBrandForm({ name: brand.name, categories: brand.categories })
  // The version the operator saw, so that a newer change is not overwritten unseen.
  const [version, setVersion] = useState(brand.version)
  const { setFocus } = form
  useEffect(() => setFocus('name'), [setFocus])

  const save = useMutation({
    mutationFn: (values: BrandValues) =>
      api.put('/api/v1/admin/brands/{id}', {
        path: { id: brand.id },
        body: { ...values, version },
      }),
    onSuccess: async (_, { name }) => {
      await client.invalidateQueries({ queryKey: brandsKey })
      onSaved(`บันทึกรายละเอียดของ ${name} แล้ว`)
    },
    onError: async (error) => {
      await client.invalidateQueries({ queryKey: brandsKey })
      if (!(error instanceof ProblemDetailsError && error.code === 'brand_changed')) return
      const latest = client.getQueryData(brandQuery(brand.id).queryKey)
      if (!latest) return
      setVersion(latest.version)
      form.reset({ name: latest.name, categories: latest.categories })
    },
  })

  return (
    <form
      noValidate
      aria-label="แก้ไขรายละเอียด"
      className="space-y-4"
      onSubmit={(event) => void form.handleSubmit((values) => save.mutate(values))(event)}
    >
      <ErrorAlert
        error={save.error}
        texts={{
          brand_changed: 'ข้อมูลแบรนด์ถูกเปลี่ยนไปแล้ว ตรวจสอบข้อมูลล่าสุด แล้วบันทึกอีกครั้งหากยังต้องการ',
        }}
      />
      <BrandFields form={form}>
        <Button type="submit" loading={save.isPending}>
          บันทึกรายละเอียด
        </Button>
        <Button variant="quiet" onClick={onCancel}>
          ยกเลิก
        </Button>
      </BrandFields>
    </form>
  )
}
