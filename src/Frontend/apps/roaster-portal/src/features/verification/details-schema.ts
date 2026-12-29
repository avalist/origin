import { z } from 'zod'
import type { Details } from './queries'

const line = (max: number) => z.string().trim().max(max, `ใช้ไม่เกิน ${max} ตัวอักษร`)
const digits = (count: number) =>
  z
    .string()
    .trim()
    .regex(new RegExp(`^(\\d{${count}})?$`), `กรอกตัวเลข ${count} หลัก`)
const registrationNumber = digits(13)
const email = z
  .string()
  .trim()
  .max(256, 'อีเมลยาวเกินไป')
  .regex(/^(\S+@\S+\.\S+)?$/, 'กรอกอีเมลให้ถูกต้อง')
const phone = z
  .string()
  .trim()
  .max(32, 'ใช้ไม่เกิน 32 ตัวอักษร')
  .regex(/^((?=(\D*\d){8})[\d+\-() ]+)?$/, 'กรอกเบอร์โทรศัพท์อย่างน้อย 8 หลัก')

const fields = z.object({
  sellerType: z.string(),
  legalName: line(200),
  registrationNumber: z.string().trim(),
  publicName: line(200),
  categories: z.array(z.string()),
  roles: z.array(z.string()),
  addressLine: line(300),
  subdistrict: line(100),
  district: line(100),
  province: line(100),
  postalCode: digits(5),
  fullAddressIsPublic: z.boolean(),
  contactName: line(200),
  contactEmail: email,
  contactPhone: phone,
  publicEmail: email,
  publicPhone: phone,
}) satisfies z.ZodType<Record<keyof Details, unknown>>

/** Mirrors the server's rules, which decide. A draft may leave anything empty. */
export const detailsSchema = fields.superRefine((details, context) => {
  // Only a company sees this field, so nobody else could correct it.
  if (details.sellerType !== 'company') return
  const problem = registrationNumber.safeParse(details.registrationNumber).error?.issues[0]
  if (problem)
    context.addIssue({ code: 'custom', path: ['registrationNumber'], message: problem.message })
})

export type DetailsValues = z.infer<typeof detailsSchema>

export const toValues = (details: Details) =>
  Object.fromEntries(
    Object.entries(details).map(([field, value]) => [field, value ?? '']),
  ) as DetailsValues

/** The number of a person would be their national ID, so it is never sent. */
export const toDetails = (values: DetailsValues): Details => ({
  ...values,
  registrationNumber: values.sellerType === 'company' ? values.registrationNumber : null,
})
