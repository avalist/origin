import { z } from 'zod'
import { today } from './labels'

export type Action = 'approve' | 'pause' | 'reopen' | 'revoke'

const text = (maximum: number, message: string) =>
  z.string().trim().min(1, message).max(maximum, `ใช้ไม่เกิน ${maximum} ตัวอักษร`)
const unused = z.string()

/** Mirrors the server's rules, which decide. A field that the action does not show is not checked. */
export function changeSchema(
  action: Action,
  { asksScope, asksChannel }: { asksScope: boolean; asksChannel: boolean },
) {
  const isApproval = action === 'approve'
  const needsFounder = isApproval || action === 'reopen'
  return z
    .object({
      scope: asksScope ? z.string().min(1, 'เลือกขอบเขต') : unused,
      brandId: z.string().trim(),
      reason: isApproval
        ? unused
        : z.string().trim().min(10, 'ใช้อย่างน้อย 10 ตัวอักษร').max(300, 'ใช้ไม่เกิน 300 ตัวอักษร'),
      alternateChannel: asksChannel ? text(300, 'ระบุช่องทางอื่นที่ปลอดภัยสำหรับผู้ที่มีเรื่องค้างอยู่') : unused,
      gates: isApproval ? z.array(z.string()).min(1, 'เลือกอย่างน้อย 1 ข้อ') : z.array(z.string()),
      policyVersion: isApproval ? text(64, 'กรอกเวอร์ชันของนโยบาย') : unused,
      founderName: needsFounder ? text(128, 'กรอกชื่อผู้ก่อตั้ง') : unused,
      authorizedOn: needsFounder
        ? z
            .string()
            .min(1, 'เลือกวันที่')
            .refine((value) => value <= today(), 'ต้องเป็นวันนี้หรือก่อนหน้า')
        : unused,
      evidenceReference: needsFounder ? text(300, 'ระบุว่าหลักฐานอยู่ที่ไหน') : unused,
      endsOn: isApproval
        ? z.string().refine((value) => !value || value >= today(), 'ต้องเป็นวันนี้หรือหลังจากนี้')
        : unused,
    })
    .refine((values) => values.scope !== 'brand' || z.guid().safeParse(values.brandId).success, {
      path: ['brandId'],
      message: 'กรอกรหัสแบรนด์ให้ครบ เช่น 01234567-89ab-cdef-0123-456789abcdef',
      // Otherwise it is checked only when every other field is already valid.
      when: () => true,
    })
}

export type ChangeValues = z.infer<ReturnType<typeof changeSchema>>
