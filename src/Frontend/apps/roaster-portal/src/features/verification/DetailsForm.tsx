import { zodResolver } from '@hookform/resolvers/zod'
import { ErrorAlert } from '@origin/account'
import { ProblemDetailsError } from '@origin/api-client'
import { Button, Checkbox, CheckboxList, Field, FormActions, Input, Select } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useEffect, useState, type ComponentProps } from 'react'
import { Controller, useForm, useWatch, type UseFormReturn } from 'react-hook-form'
import { api } from '../../shared/api'
import { categories, categoryName } from '../../shared/labels'
import { detailText } from './DetailsFacts'
import { detailsSchema, toDetails, toValues, type DetailsValues } from './details-schema'
import {
  detailFields,
  partNames,
  roles,
  sellerRoleName,
  sellerTypeName,
  sellerTypes,
  verificationErrors,
} from './labels'
import { verificationQuery, type Details, type Submission } from './queries'

type Form = UseFormReturn<DetailsValues>
const fields = Object.keys(detailFields) as (keyof Details)[]
const isSame = (one: unknown, other: unknown) => JSON.stringify(one) === JSON.stringify(other)

/** Changes one part of the details. The rest is sent back as it was, because the API saves all of them together. */
export function DetailsForm({
  draft,
  part,
  onUnsaved,
  onSaved,
  onCancel,
}: {
  draft: Submission
  part: 'business' | 'premises'
  onUnsaved: (isUnsaved: boolean) => void
  onSaved: (message: string) => void
  onCancel: () => void
}) {
  const client = useQueryClient()
  // What the owner started from. A newer change, such as from another tab, must not be overwritten unseen.
  const [base, setBase] = useState(draft)
  const [clashes, setClashes] = useState<string[]>([])
  const form = useForm({
    resolver: zodResolver(detailsSchema),
    defaultValues: toValues(draft.details),
  })
  const { setFocus } = form
  useEffect(() => setFocus(part === 'business' ? 'sellerType' : 'addressLine'), [setFocus, part])

  const values = useWatch({ control: form.control }) as DetailsValues
  const start = toValues(base.details)
  const changed = fields.filter((field) => !isSame(values[field], start[field])).length
  useEffect(() => onUnsaved(changed > 0), [onUnsaved, changed])
  // The form also goes away when the draft was submitted in another tab, and nothing can be saved then.
  useEffect(() => () => onUnsaved(false), [onUnsaved])

  const save = useMutation({
    mutationFn: (body: DetailsValues) =>
      api.put('/api/v1/brand/verification/draft', {
        body: { version: base.version, details: toDetails(body) },
      }),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: verificationQuery.queryKey })
      onSaved(`บันทึก${partNames[part]}แล้ว`)
    },
    onError: async (error) => {
      if (!(error instanceof ProblemDetailsError)) return
      for (const field of fields) {
        if (error.fieldErrors[`details.${field}`])
          form.setError(field, { message: 'ตรวจสอบข้อมูลช่องนี้' })
      }
      if (error.code !== 'submission_changed' && error.code !== 'submission_waiting') return
      await client.invalidateQueries({ queryKey: verificationQuery.queryKey })
      const latest = client.getQueryData(verificationQuery.queryKey)?.inProgress
      if (latest?.status !== 'draft') return
      const newer = toValues(latest.details)
      const typed = form.getValues()
      const differs: string[] = []
      for (const field of fields) {
        // What was not touched here follows the newer value.
        if (isSame(typed[field], start[field])) form.setValue(field, newer[field])
        else if (!isSame(newer[field], start[field]) && !isSame(newer[field], typed[field]))
          differs.push(`${detailFields[field].name}: ${detailText(field, latest.details) || 'ว่าง'}`)
      }
      setClashes(differs)
      setBase(latest)
    },
  })

  return (
    <form
      noValidate
      aria-label={`แก้ไข${partNames[part]}`}
      onSubmit={(event) => void form.handleSubmit((body) => save.mutate(body))(event)}
    >
      <div className="max-w-2xl space-y-4 px-4 pt-1 pb-4">
        <ErrorAlert
          error={save.error}
          texts={{
            ...verificationErrors,
            submission_changed: 'แบบร่างถูกเปลี่ยนไปแล้ว สิ่งที่กรอกไว้ยังอยู่ ตรวจสอบแล้วบันทึกอีกครั้ง',
          }}
          hint={clashes.length > 0 ? `ค่าล่าสุดในระบบที่ต่างออกไป ${clashes.join(', ')}` : undefined}
        />
        {part === 'business' ? (
          <BusinessFields form={form} sellerType={values.sellerType} />
        ) : (
          <PremisesFields form={form} />
        )}
      </div>
      <FormActions note={changed > 0 ? `แก้ไข ${changed} ช่อง ยังไม่ได้บันทึก` : 'ยังไม่มีการแก้ไข'}>
        <Button variant="quiet" onClick={onCancel}>
          ยกเลิก
        </Button>
        <Button type="submit" loading={save.isPending}>
          บันทึก
        </Button>
      </FormActions>
    </form>
  )
}

type TextField = Exclude<keyof Details, 'categories' | 'roles' | 'fullAddressIsPublic'>

const Text = ({
  form,
  field,
  label = detailFields[field].name,
  ...input
}: { form: Form; field: TextField; label?: string } & Pick<
  ComponentProps<'input'>,
  'type' | 'inputMode'
>) => (
  <Field label={label} error={form.formState.errors[field]?.message}>
    {(control) => <Input autoComplete="off" {...input} {...control} {...form.register(field)} />}
  </Field>
)

function BusinessFields({ form, sellerType }: { form: Form; sellerType: string }) {
  return (
    <>
      <Field label={detailFields.sellerType.name} error={form.formState.errors.sellerType?.message}>
        {(control) => (
          <Select {...control} {...form.register('sellerType')} className="block w-full sm:w-64">
            <option value="">เลือกประเภท</option>
            {sellerTypes.map((type) => (
              <option key={type} value={type}>
                {sellerTypeName(type)}
              </option>
            ))}
          </Select>
        )}
      </Field>
      {sellerType === 'person' && (
        <p className="text-sm text-muted-foreground">ไม่ต้องกรอกเลขบัตรประชาชนหรือบัญชีธนาคาร</p>
      )}
      <Text form={form} field="legalName" />
      {sellerType === 'company' && (
        <Text form={form} field="registrationNumber" inputMode="numeric" />
      )}
      <Text form={form} field="publicName" />
      <Choices form={form} field="categories" options={categories} name={categoryName} />
      <Choices form={form} field="roles" options={roles} name={sellerRoleName} />
    </>
  )
}

function Choices({
  form,
  field: name,
  options,
  name: optionName,
}: {
  form: Form
  field: 'categories' | 'roles'
  options: readonly string[]
  name: (code: string) => string
}) {
  return (
    <fieldset>
      <legend className="mb-1 font-medium">{detailFields[name].name}</legend>
      <Controller
        control={form.control}
        name={name}
        render={({ field }) => (
          <CheckboxList
            ref={field.ref}
            value={field.value}
            onChange={field.onChange}
            options={options.map((value) => ({ value, label: optionName(value) }))}
            className="grid grid-cols-2 gap-x-4"
          />
        )}
      />
    </fieldset>
  )
}

function PremisesFields({ form }: { form: Form }) {
  return (
    <>
      <Text form={form} field="addressLine" />
      <div className="grid gap-4 sm:grid-cols-2">
        <Text form={form} field="subdistrict" />
        <Text form={form} field="district" />
        <Text form={form} field="province" />
        <Text form={form} field="postalCode" inputMode="numeric" />
      </div>
      <Controller
        control={form.control}
        name="fullAddressIsPublic"
        render={({ field }) => (
          <label className="flex items-start gap-2.5 py-1.5">
            <Checkbox
              ref={field.ref}
              className="mt-0.5"
              checked={field.value}
              onCheckedChange={(checked) => field.onChange(checked === true)}
            />
            <span>
              แสดงที่อยู่เต็มต่อสาธารณะ
              <span className="block text-sm text-muted-foreground">
                หากไม่เลือก ผู้บริโภคจะเห็นเฉพาะอำเภอ/เขตและจังหวัด
              </span>
            </span>
          </label>
        )}
      />
      <h3 className="pt-2 font-semibold">ผู้ติดต่อสำหรับผู้ดูแลระบบ ไม่แสดงต่อสาธารณะ</h3>
      <Text form={form} field="contactName" />
      <div className="grid gap-4 sm:grid-cols-2">
        <Text form={form} field="contactEmail" type="email" />
        <Text form={form} field="contactPhone" type="tel" />
      </div>
      <h3 className="pt-2 font-semibold">ช่องทางติดต่อที่ผู้บริโภคเห็น</h3>
      <div className="grid gap-4 sm:grid-cols-2">
        <Text form={form} field="publicEmail" type="email" label="อีเมลสาธารณะ (ไม่บังคับ)" />
        <Text form={form} field="publicPhone" type="tel" label="โทรศัพท์สาธารณะ (ไม่บังคับ)" />
      </div>
    </>
  )
}
