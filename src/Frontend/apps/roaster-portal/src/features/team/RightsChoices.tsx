import { CheckboxList } from '@origin/ui'
import type { ControllerRenderProps } from 'react-hook-form'
import { rightName, rights, shortRightName } from '../../shared/labels'

const options = rights.map((right) => ({
  value: right,
  label: <span className="font-medium">{shortRightName(right)}</span>,
  description: rightName(right),
}))

export function RightsChoices({
  field: { ref, value, onChange },
  className,
}: {
  field: Pick<ControllerRenderProps<{ rights: string[] }, 'rights'>, 'ref' | 'value' | 'onChange'>
  className?: string
}) {
  return (
    <fieldset>
      <legend className="mb-1 font-medium">สิทธิ์ (ไม่เลือกเลยก็ได้)</legend>
      <CheckboxList
        ref={ref}
        value={value}
        onChange={onChange}
        options={options}
        className={className}
      />
    </fieldset>
  )
}
