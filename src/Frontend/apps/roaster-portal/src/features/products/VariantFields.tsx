import { Button, ConfirmDialog, Field, Input, Select } from '@origin/ui'
import { Plus, Trash2 } from 'lucide-react'
import { useState } from 'react'
import { useFieldArray, useWatch } from 'react-hook-form'
import type { FieldsProps } from './DetailsFields'
import { newVariant } from './draft-values'
import { availabilities, availabilityState } from './labels'
import { TermSelect } from './terms'

export function VariantFields({
  form,
  saved,
  terms,
  focusSection,
}: FieldsProps & { focusSection: () => void }) {
  // The variants have an id of their own, which the default key would replace.
  const rows = useFieldArray({ control: form.control, name: 'variants', keyName: 'key' })
  const [removing, setRemoving] = useState<number>()
  const remove = (index: number) => {
    rows.remove(index)
    focusSection()
  }

  return (
    <>
      {rows.fields.length === 0 && (
        <p className="text-muted-foreground">ยังไม่มีขนาด เพิ่มน้ำหนัก รูปแบบ และราคาที่ขายจริง</p>
      )}
      {rows.fields.map(({ key, id }, index) => (
        <Variant
          key={key}
          form={form}
          saved={saved}
          terms={terms}
          index={index}
          // Only a saved variant is lost to more than this form.
          onRemove={() => (id ? setRemoving(index) : remove(index))}
        />
      ))}
      <Button variant="quiet" onClick={() => rows.append(newVariant)}>
        <Plus />
        เพิ่มขนาด
      </Button>
      <ConfirmDialog
        open={removing !== undefined}
        title={`นำขนาดที่ ${(removing ?? 0) + 1} ออกใช่ไหม`}
        action="นำขนาดออก"
        cancel="เก็บขนาดไว้"
        onCancel={() => setRemoving(undefined)}
        onConfirm={() => {
          if (removing !== undefined) rows.remove(removing)
          setRemoving(undefined)
        }}
        onClosed={focusSection}
      >
        <p>ขนาดและราคานี้จะหายจากแบบร่างเมื่อกดบันทึก</p>
      </ConfirmDialog>
    </>
  )
}

function Variant({
  form,
  saved,
  terms,
  index,
  onRemove,
}: FieldsProps & { index: number; onRemove: () => void }) {
  const { id, format } = useWatch({ control: form.control, name: `variants.${index}` })
  const before = saved.variants.find((variant) => id !== '' && variant.id === id)
  const errors = form.formState.errors.variants?.[index]
  const name = `ขนาดที่ ${index + 1}`
  return (
    <fieldset className="min-w-0 space-y-3 border-b pb-4">
      <legend className="mb-2 font-semibold">{name}</legend>
      <div className="grid items-start gap-4 sm:grid-cols-2 lg:grid-cols-3">
        <Field label="น้ำหนัก (กรัม)" error={errors?.grams?.message}>
          {(control) => (
            <Input
              {...control}
              {...form.register(`variants.${index}.grams`)}
              inputMode="numeric"
              autoComplete="off"
            />
          )}
        </Field>
        <TermSelect
          control={form.control}
          name={`variants.${index}.format`}
          label="รูปแบบ"
          choices={terms.choices('format', [before?.format])}
        />
        {terms.needsGrind(format) && (
          <TermSelect
            control={form.control}
            name={`variants.${index}.grind`}
            label="ระดับการบด"
            choices={terms.choices('grind', [before?.grind])}
          />
        )}
        <Field label="ราคา (บาท)" error={errors?.priceThb?.message}>
          {(control) => (
            <Input
              {...control}
              {...form.register(`variants.${index}.priceThb`)}
              inputMode="decimal"
              autoComplete="off"
            />
          )}
        </Field>
        <Field label="สถานะขาย" error={errors?.availability?.message}>
          {(control) => (
            <Select
              {...control}
              {...form.register(`variants.${index}.availability`)}
              className="block w-full"
            >
              <option value="">ยังไม่ได้เลือก</option>
              {availabilities.map((code) => (
                <option key={code} value={code}>
                  {availabilityState(code).name}
                </option>
              ))}
            </Select>
          )}
        </Field>
      </div>
      <Button variant="quiet" size="small" aria-label={`นำออก – ${name}`} onClick={onRemove}>
        <Trash2 />
        นำออก
      </Button>
    </fieldset>
  )
}
