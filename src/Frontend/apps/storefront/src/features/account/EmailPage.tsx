import type { components } from '@origin/api-client'
import { ConsumerFrame } from '../../shared/ConsumerFrame'
import { EmailForm, ProblemAlert, textLink } from '../../shared/consumer-forms'
import { ConfirmFirst } from './ConfirmFirst'

type Schemas = components['schemas']

/** Adds an email or changes it. The code is entered on the page that signing in uses too. */
export const EmailPage = ({
  session,
  canOpenAccount,
  problem,
}: {
  session: Schemas['ConsumerSessionResponse']
  canOpenAccount: boolean
  problem: unknown
}) => (
  <ConsumerFrame title={session.email ? 'เปลี่ยนอีเมล' : 'เพิ่มอีเมล'}>
    <ProblemAlert problem={problem} />
    {session.email && (
      <p>
        อีเมลตอนนี้คือ <strong className="font-semibold break-words">{session.email}</strong>{' '}
        เมื่อเปลี่ยนแล้ว เราจะแจ้งไปที่อีเมลนี้ และใช้เข้าสู่ระบบไม่ได้อีก
      </p>
    )}
    {!canOpenAccount ? (
      <p>ตอนนี้ยังเพิ่มหรือเปลี่ยนอีเมลไม่ได้ ลองใหม่ภายหลัง</p>
    ) : session.isFresh ? (
      <>
        <p>เราจะส่งรหัส 6 หลักไปที่อีเมลใหม่ อีเมลจะเปลี่ยนเมื่อคุณกรอกรหัสแล้ว</p>
        <EmailForm action="/account/email/send" label="อีเมลใหม่" problem={problem} />
      </>
    ) : (
      <ConfirmFirst page="/account/email" change={session.email ? 'เปลี่ยนอีเมล' : 'เพิ่มอีเมล'} />
    )}
    <p>
      <a href="/account" className={textLink}>
        กลับไปบัญชีของฉัน
      </a>
    </p>
  </ConsumerFrame>
)
