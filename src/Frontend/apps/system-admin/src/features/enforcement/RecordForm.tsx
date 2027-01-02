import { zodResolver } from '@hookform/resolvers/zod'
import { Field, Select, Textarea } from '@origin/ui'
import { useForm, useWatch } from 'react-hook-form'
import { z } from 'zod'
import { api } from '../../shared/api'
import { isActive, type Enforcement } from '../../shared/enforcement'
import {
  DecisionChoices,
  ReasonField,
  reasonSchema,
  ReviewForm,
  type FormProps,
} from '../../shared/ReviewForm'
import { actionName, effectsOn, enforcementErrors, targetNames, targets } from './labels'
import { useEnforcement } from './queries'

const schema = z.object({
  target: z.string(),
  kind: z.string({ error: 'เลือกมาตรการ' }).min(1, 'เลือกมาตรการ'),
  reason: reasonSchema,
  note: z.string().trim().min(10, 'ใช้อย่างน้อย 10 ตัวอักษร').max(2000, 'ใช้ไม่เกิน 2,000 ตัวอักษร'),
})
type Values = z.infer<typeof schema>

/** Warns, or hides something at once. Every action is asked about first, because the owner is told of it. */
export function RecordForm({
  productId,
  updateId,
  actions,
  onSaved,
  ...props
}: {
  /** The only possible target. With neither, the choice is between the brand and its storefront. */
  productId?: string
  updateId?: string
  /** Those that can stand in the way of a new one. */
  actions: Enforcement[]
} & FormProps) {
  const { brandId } = props
  const only = productId ? 'product' : updateId ? 'update' : undefined
  const form = useForm<Values>({
    resolver: zodResolver(schema),
    defaultValues: { target: only ?? 'brand', kind: '', reason: '', note: '' },
  })
  const { errors } = form.formState
  const target = useWatch({ control: form.control, name: 'target' })
  const save = useEnforcement(
    brandId,
    (values: Values) =>
      api.post('/api/v1/admin/brands/{id}/enforcement', {
        path: { id: brandId },
        body: { ...values, productId: productId ?? null, updateId: updateId ?? null },
      }),
    (values) => onSaved(`บันทึกมาตรการแล้ว: ${actionName(values)}`),
  )

  return (
    <ReviewForm
      {...props}
      title="เพิ่มมาตรการ"
      action="บันทึกมาตรการ"
      form={form}
      decision={save}
      texts={enforcementErrors}
      isOver={false}
      confirm={(values) => ({
        title: `${actionName(values)}ใช่ไหม`,
        text: `${effectsOn(values.target)[values.kind]} เจ้าของแบรนด์จะเห็นเหตุผลและได้รับอีเมลแจ้ง`,
        action: `ยืนยัน${actionName(values)}`,
      })}
    >
      {!only && (
        <Field label="ใช้กับ">
          {(control) => (
            <Select
              {...control}
              {...form.register('target', {
                // The other target may not have the chosen kind.
                onChange: () => form.setValue('kind', ''),
              })}
              className="block max-w-xs"
            >
              {targets.map((value) => (
                <option key={value} value={value}>
                  {targetNames[value]}
                </option>
              ))}
            </Select>
          )}
        </Field>
      )}
      <DecisionChoices
        legend="มาตรการ"
        choices={Object.entries(effectsOn(target)).map(([kind, description]) => ({
          value: kind,
          name: actionName({ kind, target }),
          description,
          obstacle: actions.some(
            (action) => isActive(action) && action.kind === kind && action.target === target,
          )
            ? 'มีมาตรการนี้ที่ยังมีผลอยู่แล้ว'
            : undefined,
        }))}
        error={errors.kind?.message}
        field={form.register('kind')}
      />
      <ReasonField error={errors.reason?.message} field={form.register('reason')} />
      <Field
        label="บันทึกหลักฐาน เฉพาะผู้ดูแลเห็น เจ้าของไม่เห็น (10 ถึง 2,000 ตัวอักษร)"
        error={errors.note?.message}
      >
        {(control) => <Textarea {...control} {...form.register('note')} rows={4} />}
      </Field>
    </ReviewForm>
  )
}
