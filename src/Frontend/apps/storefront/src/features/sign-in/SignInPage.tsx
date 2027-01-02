import type { components } from '@origin/api-client'
import { ConsumerFrame } from '../../shared/ConsumerFrame'
import { ActionForm, EmailForm, ProblemAlert, textLink } from '../../shared/consumer-forms'
import { KnownEmailForm, ProviderButtons } from './forms'

type Schemas = components['schemas']

const Or = () => (
  <p className="flex items-center gap-4 text-muted-foreground before:h-px before:flex-1 before:bg-border after:h-px after:flex-1 after:bg-border">
    หรือใช้บัญชี
  </p>
)

/** Opens an account or signs in to one. Nothing here says whether an email has an account. */
export const SignInPage = ({
  signIn,
  session,
  problem,
  returnTo,
}: {
  signIn: Schemas['ConsumerSignInResponse']
  session: Schemas['ConsumerSessionResponse'] | null
  problem: unknown
  returnTo: string
}) => {
  if (session) return <ConfirmPage {...{ signIn, session, problem, returnTo }} />
  return (
    <ConsumerFrame title="เข้าสู่ระบบ">
      <ProblemAlert problem={problem} />
      <p>
        {signIn.canOpenAccount
          ? 'กรอกอีเมลแล้วเราจะส่งรหัส 6 หลักไปให้ ไม่ต้องตั้งรหัสผ่าน ถ้ายังไม่มีบัญชี เราจะเปิดให้หลังจากคุณยืนยันรหัส'
          : 'ตอนนี้ยังเปิดบัญชีใหม่ไม่ได้ ถ้าอีเมลของคุณมีบัญชีอยู่แล้ว เราจะส่งรหัสไปให้'}
      </p>
      <p>
        เราเก็บเฉพาะสิ่งที่ใช้ดูแลบัญชี อ่านได้ใน{' '}
        <a href="/privacy" className={textLink}>
          ประกาศความเป็นส่วนตัว
        </a>
      </p>
      <EmailForm problem={problem} returnTo={returnTo} />
      {signIn.providers.length > 0 && (
        <>
          <Or />
          <ProviderButtons providers={signIn.providers} returnTo={returnTo} />
        </>
      )}
    </ConsumerFrame>
  )
}

/** For somebody who is signed in already. It offers only the ways of their account, which make the sign-in fresh. */
const ConfirmPage = ({
  signIn,
  session,
  problem,
  returnTo,
}: {
  signIn: Schemas['ConsumerSignInResponse']
  session: Schemas['ConsumerSessionResponse']
  problem: unknown
  returnTo: string
}) => {
  const providers = session.providers.filter((provider) => signIn.providers.includes(provider))
  return (
    <ConsumerFrame title="ยืนยันว่าเป็นคุณ">
      <ProblemAlert problem={problem} />
      <p>คุณเข้าสู่ระบบอยู่แล้ว ก่อนเปลี่ยนเรื่องสำคัญของบัญชี ยืนยันอีกครั้งด้วยวิธีที่บัญชีนี้ใช้อยู่</p>
      {session.email && (
        <>
          <p>
            อีเมลของบัญชีนี้คือ <strong className="font-semibold">{session.email}</strong>
          </p>
          <KnownEmailForm email={session.email} label="ส่งรหัสไปที่อีเมลนี้" returnTo={returnTo} />
        </>
      )}
      {session.email && providers.length > 0 && <Or />}
      {providers.length > 0 && <ProviderButtons providers={providers} returnTo={returnTo} />}
      <div className="border-t pt-6">
        <ActionForm action="/account/sign-out" label="ออกจากระบบ" variant="quiet" />
      </div>
    </ConsumerFrame>
  )
}
