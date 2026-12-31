import { ErrorAlert } from '@origin/account'
import { ProblemDetailsError } from '@origin/api-client'
import { Button, Facts, FormActions } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Fragment, useEffect, useState } from 'react'
import { useWatch } from 'react-hook-form'
import { api } from '../../shared/api'
import { formatDay } from '../../shared/time'
import { BrandFields, useBrandForm, type BrandValues } from './BrandForm'
import { categoryName } from './labels'
import { LastActive } from './LastActive'
import { brandQuery, brandsKey, type BrandDetail } from './queries'

export const BrandFacts = ({ brand }: { brand: BrandDetail }) => (
  <Facts
    items={[
      ['ชื่อแบรนด์', brand.name],
      ['หมวดสินค้า', brand.categories.map(categoryName).join(' · ')],
      ['ลงทะเบียนเมื่อ', formatDay(brand.createdAt)],
      [
        'ใช้งานล่าสุด',
        <Fragment key="active">
          <LastActive brand={brand} />
          {brand.isInactive && (
            <span className="block text-sm text-muted-foreground">
              ไม่มีใครจากแบรนด์เข้าสู่ระบบเป็นเวลานาน สินค้าทั้งหมดจึงถูกซ่อนจนกว่าแบรนด์จะยืนยันว่าข้อมูลยังเป็นปัจจุบัน
            </span>
          )}
        </Fragment>,
      ],
      ['รหัสแบรนด์', brand.id],
    ]}
  />
)

const fields = ['name', 'categories'] as const
const isSame = (one: string | string[], other: string | string[]) =>
  [one].flat().sort().join('\n') === [other].flat().sort().join('\n')

export function EditBrand({
  brand,
  onUnsaved,
  onSaved,
  onCancel,
}: {
  brand: BrandDetail
  onUnsaved: (isUnsaved: boolean) => void
  onSaved: (message: string) => void
  onCancel: () => void
}) {
  const client = useQueryClient()
  // What the operator started from. A newer change by someone else must not be overwritten unseen.
  const [base, setBase] = useState(brand)
  const [newer, setNewer] = useState<Partial<BrandValues>>({})
  const form = useBrandForm({ name: brand.name, categories: brand.categories })
  const { setFocus } = form
  useEffect(() => setFocus('name'), [setFocus])

  const [name, chosen] = useWatch({ control: form.control, name: fields })
  const values = { name, categories: chosen }
  const changed = fields.filter((field) => !isSame(values[field], base[field])).length
  useEffect(() => onUnsaved(changed > 0), [onUnsaved, changed])

  const save = useMutation({
    mutationFn: (body: BrandValues) =>
      api.put('/api/v1/admin/brands/{id}', {
        path: { id: brand.id },
        body: { ...body, version: base.version },
      }),
    onSuccess: async (_, { name }) => {
      await client.invalidateQueries({ queryKey: brandsKey })
      onSaved(`บันทึกข้อมูลของ ${name} แล้ว`)
    },
    onError: async (error) => {
      await client.invalidateQueries({ queryKey: brandsKey })
      if (!(error instanceof ProblemDetailsError && error.code === 'brand_changed')) return
      const latest = client.getQueryData(brandQuery(brand.id).queryKey)
      if (!latest) return
      const typed = form.getValues()
      const clashes: Partial<BrandValues> = {}
      for (const field of fields) {
        // A field that was not touched here follows the newer value.
        if (isSame(typed[field], base[field])) form.setValue(field, latest[field])
        else if (!isSame(latest[field], base[field]) && !isSame(latest[field], typed[field]))
          Object.assign(clashes, { [field]: latest[field] })
      }
      setNewer(clashes)
      setBase(latest)
    },
  })

  const hasClash = Object.keys(newer).length > 0
  return (
    <form
      noValidate
      aria-label="แก้ไขข้อมูลทั่วไป"
      onSubmit={(event) => void form.handleSubmit((body) => save.mutate(body))(event)}
    >
      <div className="max-w-2xl space-y-4 px-4 pt-1 pb-4">
        <ErrorAlert
          error={save.error}
          texts={{
            brand_changed: hasClash
              ? 'ข้อมูลแบรนด์ถูกเปลี่ยนไปแล้ว สิ่งที่กรอกไว้ยังอยู่ เทียบกับค่าล่าสุดด้านล่าง แล้วบันทึกอีกครั้ง'
              : 'ข้อมูลแบรนด์ถูกเปลี่ยนไปแล้ว ตรวจสอบข้อมูลล่าสุด แล้วบันทึกอีกครั้งหากยังต้องการ',
          }}
        />
        <BrandFields
          form={form}
          newer={newer}
          onTakeNewer={(field) => {
            form.setValue(field, base[field], { shouldValidate: true })
            setNewer({ ...newer, [field]: undefined })
            setFocus(field)
          }}
        />
      </div>
      <FormActions note={changed > 0 ? `แก้ไข ${changed} ช่อง ยังไม่ได้บันทึก` : 'ยังไม่มีการแก้ไข'}>
        <Button variant="quiet" onClick={onCancel}>
          ยกเลิก
        </Button>
        <Button type="submit" loading={save.isPending}>
          บันทึก
        </Button>
      </FormActions>
    </form>
  )
}
