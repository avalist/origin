import type { components } from '@origin/api-client'
import { Button } from '@origin/ui'
import { ConsumerFrame } from '../../shared/ConsumerFrame'
import { ProblemAlert, textLink } from '../../shared/consumer-forms'
import { providerName } from '../../shared/providers'
import { ConfirmFirst } from './ConfirmFirst'

/** Where each provider lists the apps that somebody signed in to. */
const appLists: Record<string, string> = {
  google: 'บัญชี Google ในหน้าการเชื่อมต่อของบุคคลที่สาม',
  line: 'แอป LINE ที่ ตั้งค่า > บัญชี > แอปที่อนุญาต (Authorized apps)',
  facebook: 'Facebook ที่ การตั้งค่า > แอพและเว็บไซต์',
  microsoft: 'บัญชี Microsoft ที่ ความเป็นส่วนตัว > การเข้าถึงของแอป (App access)',
}

export const DeletePage = ({
  session: { email, emailCodes, providers, isFresh },
  problem,
}: {
  session: components['schemas']['ConsumerSessionResponse']
  problem: unknown
}) => (
  <ConsumerFrame title="ลบบัญชี">
    <ProblemAlert problem={problem} />
    <p>
      <strong className="font-semibold">ลบแล้วกู้คืนไม่ได้</strong> ไม่ว่าโดยคุณหรือโดยเรา
    </p>
    <Part title="สิ่งที่จะถูกลบ">
      {email && (
        <li>
          อีเมล <span className="break-words">{email}</span>
        </li>
      )}
      {providers.length > 0 && <li>การเชื่อมกับ {providers.map(providerName).join(', ')}</li>}
      <li>การเข้าสู่ระบบในทุกอุปกรณ์</li>
      <li>สินค้าที่บันทึกและร้านที่ติดตาม กับบันทึกว่าคุณกดไปหาแบรนด์ไหน ซึ่งจะถูกลบตามหลังไม่กี่นาที</li>
    </Part>
    <Part title="สิ่งที่ยังอยู่">
      <li>จำนวนรวมที่แบรนด์เห็น ซึ่งไม่บอกว่าเป็นใคร</li>
      {email && <li>อีเมลของคุณ จนกว่าเราจะส่งอีเมลแจ้งฉบับสุดท้าย ไม่เกิน 24 ชั่วโมง</li>}
      {emailCodes && <li>จำนวนครั้งที่ขอรหัส ไม่เกิน 24 ชั่วโมง เพื่อกันการส่งรหัสรบกวน โดยไม่เก็บตัวอีเมลไว้</li>}
    </Part>
    {providers.length > 0 && (
      <Part
        title="เอาเราออกจากผู้ให้บริการ"
        intro="ผู้ให้บริการอาจยังแสดง Coffee Collective ในรายการแอปที่เคยใช้ เอาออกเองได้ที่"
      >
        {providers.map((provider) => (
          <li key={provider}>{appLists[provider] ?? providerName(provider)}</li>
        ))}
      </Part>
    )}
    {isFresh ? (
      <form action="/account/delete/confirm" method="post" className="space-y-4 border-t pt-6">
        <label className="flex min-h-11 items-center gap-3">
          <input
            type="checkbox"
            name="confirmed"
            value="1"
            required
            className="size-5 shrink-0 accent-primary focus-visible:outline-offset-2"
          />
          <span className="min-w-0">ฉันเข้าใจว่าลบแล้วกู้คืนไม่ได้</span>
        </label>
        <Button type="submit" className="w-full">
          ลบบัญชีถาวร
        </Button>
      </form>
    ) : (
      <ConfirmFirst page="/account/delete" change="ลบบัญชี" />
    )}
    <p>
      <a href="/account" className={textLink}>
        ไม่ลบ กลับไปบัญชีของฉัน
      </a>
    </p>
  </ConsumerFrame>
)

const Part = ({
  title,
  intro,
  children,
}: {
  title: string
  intro?: string
  children: React.ReactNode
}) => (
  <section>
    <h2 className="text-title font-semibold">{title}</h2>
    {intro && <p className="mt-2">{intro}</p>}
    <ul className="mt-2 list-disc space-y-1 pl-5">{children}</ul>
  </section>
)

/** For a guest who comes from deleting their account. */
export const DeletedPage = () => (
  <ConsumerFrame title="ลบบัญชีแล้ว">
    <p>
      ถ้าบัญชีมีอีเมล เราจะส่งอีเมลแจ้งฉบับสุดท้ายไปให้ อีเมลหรือผู้ให้บริการเดิมใช้เปิดบัญชีใหม่ได้ แต่จะไม่มีอะไรจากบัญชีเก่า
    </p>
    <p>
      <a href="/" className={textLink}>
        ไปหน้าแรก
      </a>
    </p>
  </ConsumerFrame>
)
