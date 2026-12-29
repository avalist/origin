import { zodResolver } from '@hookform/resolvers/zod'
import { Button, CheckboxList, Field, FieldError, Input } from '@origin/ui'
import { useId, type ReactNode } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { z } from 'zod'
import { categories, categoryName } from './labels'

/** Mirrors the server's rules, which decide. */
const schema = z.object({
  name: z.string().trim().min(1, 'กรอกชื่อแบรนด์').max(120, 'ใช้ไม่เกิน 120 ตัวอักษร'),
  categories: z.array(z.string()).min(1, 'เลือกอย่างน้อย 1 หมวด'),
})

export type BrandValues = z.infer<typeof schema>

export const useBrandForm = (defaultValues: BrandValues = { name: '', categories: [] }) =>
  useForm({ resolver: zodResolver(schema), defaultValues })

export function BrandFields({
  form,
  newer = {},
  onTakeNewer,
  children,
}: {
  form: ReturnType<typeof useBrandForm>
  /** Values that someone else saved while the same field was being changed here. */
  newer?: Partial<BrandValues>
  onTakeNewer?: (field: keyof BrandValues) => void
  children?: ReactNode
}) {
  const errorId = useId()
  const { errors } = form.formState
  return (
    <>
      <div className="space-y-2">
        <Field label="ชื่อแบรนด์" error={errors.name?.message}>
          {(control) => <Input {...control} {...form.register('name')} autoComplete="off" />}
        </Field>
        {newer.name !== undefined && (
          <Newer field="ชื่อแบรนด์" value={newer.name} onTake={() => onTakeNewer?.('name')} />
        )}
      </div>
      <div className="space-y-2">
        <fieldset aria-describedby={errors.categories ? errorId : undefined}>
          <legend className="mb-1 font-medium">หมวดสินค้า</legend>
          <Controller
            control={form.control}
            name="categories"
            render={({ field }) => (
              <CheckboxList
                ref={field.ref}
                value={field.value}
                onChange={field.onChange}
                options={categories.map((value) => ({ value, label: categoryName(value) }))}
                className="grid grid-cols-2 gap-x-4"
              />
            )}
          />
          {errors.categories?.message && (
            <FieldError id={errorId}>{errors.categories.message}</FieldError>
          )}
        </fieldset>
        {newer.categories && (
          <Newer
            field="หมวดสินค้า"
            value={newer.categories.map(categoryName).join(' · ')}
            onTake={() => onTakeNewer?.('categories')}
          />
        )}
      </div>
      {children}
    </>
  )
}

function Newer({ field, value, onTake }: { field: string; value: string; onTake: () => void }) {
  return (
    <div className="flex flex-wrap items-center justify-between gap-x-4 gap-y-2 rounded-thumb bg-status-wait-bg px-3 py-2 text-status-wait">
      <p className="min-w-0 break-words">
        ค่าล่าสุดในระบบ: <span className="font-semibold">{value}</span>
      </p>
      <Button variant="quiet" size="small" aria-label={`ใช้ค่าล่าสุดของ${field}`} onClick={onTake}>
        ใช้ค่าล่าสุด
      </Button>
    </div>
  )
}
