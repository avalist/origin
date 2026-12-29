import { Field, Input, Textarea } from '@origin/ui'
import type { UseFormReturn } from 'react-hook-form'
import type { DraftValues } from './draft-values'
import { attributesOf, hasCacaoPercentage } from './labels'
import type { Draft } from './queries'
import { TermSelect, type Terms } from './terms'

export interface FieldsProps {
  form: UseFormReturn<DraftValues>
  /** As it is on the server, which keeps a retired term only where it already is. */
  saved: Draft
  terms: Terms
}

export function DetailsFields({ form, saved, terms }: FieldsProps) {
  const { errors } = form.formState
  return (
    <div className="max-w-2xl space-y-4">
      <Field label="ชื่อสินค้า" error={errors.title?.message}>
        {(control) => <Input {...control} {...form.register('title')} autoComplete="off" />}
      </Field>
      <Field label="รายละเอียด" error={errors.description?.message}>
        {(control) => <Textarea {...control} {...form.register('description')} rows={5} />}
      </Field>
      <div className="grid gap-4 sm:grid-cols-2">
        {attributesOf(saved.category).map(({ field, key, name }) => (
          <TermSelect
            key={key}
            control={form.control}
            name={`attributes.${key}`}
            label={name}
            choices={terms.choices(field, [saved.attributes[key]])}
          />
        ))}
        {hasCacaoPercentage(saved.category) && (
          <Field label="เปอร์เซ็นต์โกโก้" error={errors.attributes?.cacaoPercentage?.message}>
            {(control) => (
              <Input
                {...control}
                {...form.register('attributes.cacaoPercentage')}
                inputMode="numeric"
                autoComplete="off"
              />
            )}
          </Field>
        )}
      </div>
      <Field label="คำกล่าวอ้างเกี่ยวกับสินค้า (ไม่บังคับ)" error={errors.claims?.message}>
        {(control) => <Textarea {...control} {...form.register('claims')} />}
      </Field>
    </div>
  )
}
