import type { ComponentProps } from 'react'
import { rightName, rights } from '../../shared/labels'

export function RightsChoices(props: ComponentProps<'input'>) {
  return (
    <fieldset className="space-y-2">
      <legend className="mb-2 font-semibold">สิทธิ์ (ไม่เลือกเลยก็ได้)</legend>
      {rights.map((right) => (
        <label key={right} className="flex min-h-10 items-center gap-3">
          <input {...props} type="checkbox" value={right} className="size-5 shrink-0" />
          {rightName(right)}
        </label>
      ))}
    </fieldset>
  )
}
