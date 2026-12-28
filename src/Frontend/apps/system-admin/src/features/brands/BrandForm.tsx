import { zodResolver } from '@hookform/resolvers/zod'
import { Field, Input } from '@origin/ui'
import { useId, type ReactNode } from 'react'
import { useForm } from 'react-hook-form'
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
  children,
}: {
  form: ReturnType<typeof useBrandForm>
  children?: ReactNode
}) {
  const errorId = useId()
  const { errors } = form.formState
  return (
    <>
      <Field label="ชื่อแบรนด์" error={errors.name?.message}>
        {(control) => <Input {...control} {...form.register('name')} autoComplete="off" />}
      </Field>
      <fieldset className="space-y-2" aria-describedby={errors.categories ? errorId : undefined}>
        <legend className="mb-2 font-medium">หมวดสินค้า</legend>
        {categories.map((category) => (
          <label key={category} className="flex min-h-10 items-center gap-3">
            <input
              {...form.register('categories')}
              type="checkbox"
              value={category}
              className="size-5 shrink-0"
            />
            {categoryName(category)}
          </label>
        ))}
        {errors.categories && (
          <p id={errorId} className="font-medium">
            <span aria-hidden>! </span>
            {errors.categories.message}
          </p>
        )}
      </fieldset>
      <div className="flex flex-wrap gap-3">{children}</div>
    </>
  )
}
