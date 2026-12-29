import { Field, Select } from '@origin/ui'
import { Controller, type Control } from 'react-hook-form'
import type { DraftValues } from './draft-values'
import type { AttributeKey } from './labels'
import type { Term } from './queries'

/** The terms a draft can use. A retired one is offered only where it is already saved. */
export class Terms {
  private readonly all: Term[]

  constructor(active: Term[], retired: Term[], category: string) {
    const terms = [...active, ...retired].filter((term) => term.category === category)
    // A term can be in both while one of the two answers is older.
    this.all = [...new Map(terms.map((term) => [term.id, term])).values()]
  }

  choices(field: string, saved: readonly (string | null | undefined)[]) {
    return this.all.filter(
      (term) => term.field === field && (!term.retired || saved.includes(term.id)),
    )
  }

  isRetired = (id: string) => this.all.some((term) => term.id === id && term.retired)
  needsGrind = (format: string) => this.all.some((term) => term.id === format && term.requiresGrind)
}

export const termText = ({ label, retired }: Term) => (retired ? `${label} (เลิกใช้แล้ว)` : label)

export const RetiredNote = () => (
  <p className="text-sm font-medium text-status-wait">
    มีคำที่เลิกใช้แล้ว บันทึกต่อได้ แต่ต้องเลือกคำอื่นแทนก่อนข้อมูลจะครบ
  </p>
)

/** Controlled, because the browser forgets a value whose option arrives later. */
export function TermSelect({
  control,
  name,
  label,
  choices,
}: {
  control: Control<DraftValues>
  name:
    | `attributes.${AttributeKey}`
    | `variants.${number}.format`
    | `variants.${number}.grind`
    | 'primaryTaste'
  label: string
  choices: Term[]
}) {
  return (
    <Controller
      control={control}
      name={name}
      render={({ field, fieldState }) => (
        <div className="space-y-1">
          <Field label={label} error={fieldState.error?.message}>
            {(props) => (
              <Select {...props} {...field} className="block w-full">
                <option value="">ยังไม่ได้เลือก</option>
                {choices.map((term) => (
                  <option key={term.id} value={term.id}>
                    {termText(term)}
                  </option>
                ))}
              </Select>
            )}
          </Field>
          {choices.some(({ id, retired }) => retired && id === field.value) && <RetiredNote />}
        </div>
      )}
    />
  )
}
