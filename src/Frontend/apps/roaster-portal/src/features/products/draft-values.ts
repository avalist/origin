import { z } from 'zod'
import type { AttributeKey } from './labels'
import type { Draft, Replacement } from './queries'

const maxGrams = 2_147_483_647
const attribute = z.string()

const text = (max: number) => z.string().max(max, `ใช้ไม่เกิน ${max.toLocaleString('en-US')} ตัวอักษร`)
/** The server counts a title without the spaces around it. */
export const titleField = z.string().trim().min(1, 'กรอกชื่อสินค้า').max(200, 'ใช้ไม่เกิน 200 ตัวอักษร')

export const priceSchema = z
  .string()
  .trim()
  .regex(/^(?=.*[1-9])\d+(\.\d{1,2})?$/, 'กรอกราคามากกว่า 0 ทศนิยมไม่เกิน 2 ตำแหน่ง และไม่ใส่จุลภาค')
export const availabilitySchema = z.string().min(1, 'เลือกสถานะ')

/** What the form holds. A choice that is not made and a number that is not typed are empty texts. */
const fields = z.object({
  title: titleField,
  description: text(5000),
  claims: text(2000),
  attributes: z.object({
    origin: attribute,
    process: attribute,
    roast: attribute,
    type: attribute,
    processing: attribute,
    intendedUse: attribute,
    cacaoOrigin: attribute,
    cacaoPercentage: z
      .string()
      .trim()
      .regex(/^(100|[1-9]\d?)?$/, 'กรอกจำนวนเต็ม 1 ถึง 100'),
  } satisfies Record<AttributeKey | 'cacaoPercentage', unknown>),
  variants: z.array(
    z.object({
      /** Empty until the server has saved the variant. */
      id: z.string(),
      grams: z
        .string()
        .trim()
        .regex(/^[1-9]\d*$/, 'กรอกจำนวนเต็มมากกว่า 0')
        .refine((grams) => Number(grams) <= maxGrams, 'น้ำหนักนี้มากเกินไป'),
      format: z.string().min(1, 'เลือกรูปแบบ'),
      grind: z.string(),
      priceThb: priceSchema,
      availability: availabilitySchema,
    }),
  ),
  tastes: z.array(z.string()),
  primaryTaste: z.string(),
  tags: z.array(z.string()),
  notes: text(1000),
  imageIds: z.array(z.string()),
  coverImageId: z.string(),
})

export type DraftValues = z.infer<typeof fields>
export type VariantValues = DraftValues['variants'][number]

/** Mirrors the server's rules, which decide. A draft may lack whole sections, but not part of a variant. */
export const draftSchema = (needsGrind: (format: string) => boolean) =>
  fields.superRefine(({ variants, tastes, primaryTaste }, context) => {
    if (tastes.length > 0 && !tastes.includes(primaryTaste))
      context.addIssue({
        code: 'custom',
        path: ['primaryTaste'],
        message: 'เลือกรสหลักหนึ่งรสจากรสที่เลือกไว้',
      })
    const seen = new Set<string>()
    variants.forEach(({ grams, format, grind }, index) => {
      const isGround = needsGrind(format)
      if (isGround && !grind)
        context.addIssue({
          code: 'custom',
          path: ['variants', index, 'grind'],
          message: 'เลือกระดับการบด',
        })
      if (!grams || !format) return
      const combination = [grams, format, isGround ? grind : ''].join()
      if (seen.has(combination))
        context.addIssue({
          code: 'custom',
          path: ['variants', index, 'grams'],
          message: 'น้ำหนัก รูปแบบ และระดับการบดซ้ำกับขนาดก่อนหน้า',
        })
      seen.add(combination)
    })
  })

export const newVariant: VariantValues = {
  id: '',
  grams: '',
  format: '',
  grind: '',
  priceThb: '',
  availability: '',
}

export const toValues = (draft: Draft): DraftValues => ({
  title: draft.title,
  description: draft.description ?? '',
  claims: draft.claims ?? '',
  attributes: {
    origin: draft.attributes.origin ?? '',
    process: draft.attributes.process ?? '',
    roast: draft.attributes.roast ?? '',
    type: draft.attributes.type ?? '',
    processing: draft.attributes.processing ?? '',
    intendedUse: draft.attributes.intendedUse ?? '',
    cacaoOrigin: draft.attributes.cacaoOrigin ?? '',
    cacaoPercentage: draft.attributes.cacaoPercentage?.toString() ?? '',
  },
  variants: draft.variants.map((variant) => ({
    ...variant,
    grams: variant.grams.toString(),
    grind: variant.grind ?? '',
  })),
  tastes: draft.tastes,
  primaryTaste: draft.primaryTaste ?? '',
  tags: draft.tags,
  notes: draft.notes ?? '',
  imageIds: draft.imageIds,
  coverImageId: draft.coverImageId ?? '',
})

/** The API replaces the whole draft, so every section is sent, also what was not changed. */
export const toReplacement = (
  { attributes: { cacaoPercentage, ...terms }, ...values }: DraftValues,
  version: number,
  needsGrind: (format: string) => boolean,
): Replacement => ({
  ...values,
  version,
  description: values.description || null,
  claims: values.claims || null,
  notes: values.notes || null,
  attributes: {
    ...Object.fromEntries(Object.entries(terms).map(([key, id]) => [key, id || null])),
    cacaoPercentage: cacaoPercentage ? Number(cacaoPercentage) : null,
  },
  variants: values.variants.map(({ id, grams, format, grind, ...variant }) => ({
    ...variant,
    id: id || null,
    grams: Number(grams),
    format,
    grind: needsGrind(format) ? grind : null,
  })),
  primaryTaste: values.primaryTaste || null,
  coverImageId: values.coverImageId || null,
})
