import { FieldError } from '@origin/ui'
import { Controller, type UseFormReturn } from 'react-hook-form'
import type { StorefrontValues } from './content-values'
import { ImageChoice } from './ImageChoice'
import { paletteName } from './labels'

export function ThemeFields({
  form,
  palettes,
}: {
  form: UseFormReturn<StorefrontValues>
  /** The codes that can be chosen. */
  palettes: readonly string[]
}) {
  const { errors } = form.formState
  return (
    <>
      <fieldset className="min-w-0" aria-describedby={errors.palette ? 'palette-error' : undefined}>
        <legend className="mb-2 font-medium">ชุดสี</legend>
        <div className="grid grid-cols-[repeat(auto-fill,minmax(8rem,1fr))] gap-3">
          {palettes.map((code) => (
            <label key={code} className="cursor-pointer space-y-1.5">
              {/* Shows the colours only. The name says which palette it is. */}
              <span
                aria-hidden
                data-palette={code}
                className="block overflow-clip rounded-thumb border bg-(--surface) text-(--on)"
              >
                <span className="block px-3 pt-3 pb-2 leading-snug">
                  <span className="block font-semibold">ชื่อร้าน</span>
                  <span className="block text-sm text-(--on-soft)">ข้อความรอง</span>
                </span>
                <span className="block h-4 bg-(--floor)" />
              </span>
              <span className="flex min-h-9 items-center gap-2 pointer-coarse:min-h-11">
                <input
                  type="radio"
                  value={code}
                  className="size-4 accent-primary"
                  aria-invalid={errors.palette ? true : undefined}
                  {...form.register('palette')}
                />
                {paletteName(code)}
              </span>
            </label>
          ))}
        </div>
        {errors.palette?.message && (
          <FieldError id="palette-error">{errors.palette.message}</FieldError>
        )}
      </fieldset>
      <p className="text-muted-foreground">
        ชุดสีเปลี่ยนเฉพาะสีพื้น ส่วนหัวของหน้าร้านแสดงชื่อแบรนด์ที่ได้รับอนุมัติเสมอ
      </p>
      <div className="grid gap-4 md:grid-cols-2">
        {(
          [
            ['logoImageId', 'โลโก้ (ไม่บังคับ)'],
            ['bannerImageId', 'ภาพส่วนหัว (ไม่บังคับ)'],
          ] as const
        ).map(([name, label]) => (
          <Controller
            key={name}
            control={form.control}
            name={name}
            render={({ field, fieldState }) => (
              <ImageChoice
                label={label}
                value={field.value}
                error={fieldState.error?.message}
                onChange={field.onChange}
              />
            )}
          />
        ))}
      </div>
    </>
  )
}
