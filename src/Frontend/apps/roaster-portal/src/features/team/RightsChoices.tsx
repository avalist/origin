import type { ComponentProps } from 'react'
import { rightName, rights } from '../../shared/labels'

export function RightsChoices(props: ComponentProps<'input'>) {
  return (
    <fieldset>
      <legend className="mb-1 font-medium">สิทธิ์ (ไม่เลือกเลยก็ได้)</legend>
      {rights.map((right) => (
        <label key={right} className="flex min-h-9 items-center gap-2 pointer-coarse:min-h-11">
          <input {...props} type="checkbox" value={right} className="size-4 shrink-0" />
          {rightName(right)}
        </label>
      ))}
    </fieldset>
  )
}
