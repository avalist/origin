import { CheckboxList, Field, FieldError, Textarea } from '@origin/ui'
import { useId } from 'react'
import { Controller, useWatch } from 'react-hook-form'
import type { FieldsProps } from './DetailsFields'
import type { Term } from './queries'
import { RetiredNote, TermSelect, termText } from './terms'

export function TasteFields({ form, saved, terms }: FieldsProps) {
  const chosen = useWatch({ control: form.control, name: 'tastes' })
  const tastes = terms.choices('taste', saved.tastes)
  return (
    <div className="max-w-2xl space-y-4">
      <TermChoices
        form={form}
        name="tastes"
        label="รส เลือกได้หลายรส"
        choices={tastes}
        onChange={(ids) => {
          if (!ids.includes(form.getValues('primaryTaste')))
            form.setValue('primaryTaste', '', { shouldDirty: true })
        }}
      />
      <div className="sm:max-w-xs">
        <TermSelect
          control={form.control}
          name="primaryTaste"
          label="รสหลัก"
          // The server keeps a retired primary, and does not let another retired taste become one.
          choices={tastes.filter(
            ({ id, retired }) => chosen.includes(id) && (!retired || id === saved.primaryTaste),
          )}
        />
      </div>
      <TermChoices
        form={form}
        name="tags"
        label="แท็กกลิ่นรส (ไม่บังคับ)"
        choices={terms.choices('tag', saved.tags)}
      />
      <Field label="คำบอกรสเพิ่มเติม (ไม่บังคับ)" error={form.formState.errors.notes?.message}>
        {(control) => <Textarea {...control} {...form.register('notes')} />}
      </Field>
    </div>
  )
}

function TermChoices({
  form,
  name,
  label,
  choices,
  onChange,
}: Pick<FieldsProps, 'form'> & {
  name: 'tastes' | 'tags'
  label: string
  choices: Term[]
  onChange?: (ids: string[]) => void
}) {
  const errorId = useId()
  return (
    <Controller
      control={form.control}
      name={name}
      render={({ field, fieldState }) => (
        <fieldset
          className="min-w-0"
          data-invalid={fieldState.invalid || undefined}
          aria-describedby={fieldState.error?.message ? errorId : undefined}
        >
          <legend className="mb-1 font-medium">{label}</legend>
          <CheckboxList
            ref={field.ref}
            value={field.value}
            onChange={(ids) => {
              // In the order of the server, so that a choice that is taken back is not a change.
              field.onChange([...ids].sort())
              onChange?.(ids)
            }}
            options={choices.map((term) => ({ value: term.id, label: termText(term) }))}
            className="grid grid-cols-2 gap-x-4 sm:grid-cols-3"
          />
          {choices.some(({ id, retired }) => retired && field.value.includes(id)) && (
            <RetiredNote />
          )}
          {fieldState.error?.message && (
            <FieldError id={errorId}>{fieldState.error.message}</FieldError>
          )}
        </fieldset>
      )}
    />
  )
}
