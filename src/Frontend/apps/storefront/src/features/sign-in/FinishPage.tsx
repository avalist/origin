import type { components } from '@origin/api-client'
import { buttonVariants } from '@origin/ui'
import { ConsumerFrame } from '../../shared/ConsumerFrame'
import { ActionForm, EmailForm, ProblemAlert, textLink } from '../../shared/consumer-forms'
import { providerName } from '../../shared/providers'
import { KnownEmailForm } from './forms'

type Schemas = components['schemas']

interface FinishPageProps {
  pending: Schemas['PendingProviderResponse']
  canOpenAccount: boolean
  emailCodes: boolean
  session: Schemas['ConsumerSessionResponse'] | null
  problem: unknown
}

/** After returning from a provider that no account has. Nothing is opened or connected before a button is pressed. */
export const FinishPage = ({
  pending,
  canOpenAccount,
  emailCodes,
  session,
  problem,
}: FinishPageProps) => {
  const provider = providerName(pending.provider)
  if (session)
    return (
      <ConsumerFrame title={`เชื่อม ${provider} กับบัญชีนี้`}>
        <ProblemAlert problem={problem} />
        <ConnectChoice {...{ provider, canOpenAccount, session }} code={pending.provider} />
      </ConsumerFrame>
    )

  return (
    <ConsumerFrame title={`ยังไม่มีบัญชีที่ใช้ ${provider} นี้`}>
      <ProblemAlert problem={problem} />
      {emailCodes ? (
        <OpenChoice {...{ pending, provider, canOpenAccount, problem }} />
      ) : (
        <OpenChoiceWithoutCodes {...{ pending, provider, canOpenAccount }} />
      )}
    </ConsumerFrame>
  )
}

function ConnectChoice({
  provider,
  code,
  canOpenAccount,
  session,
}: {
  provider: string
  code: string
  canOpenAccount: boolean
  session: Schemas['ConsumerSessionResponse']
}) {
  const hasOther = session.providers.includes(code)
  return (
    <>
      <p>
        {hasOther
          ? `บัญชีของคุณเชื่อมกับ ${provider} อีกบัญชีไว้แล้ว เลิกเชื่อมบัญชีนั้นก่อนจึงจะใช้บัญชีนี้ได้`
          : canOpenAccount
            ? `เมื่อเชื่อมแล้ว คุณใช้ ${provider} เข้าสู่ระบบบัญชีนี้ได้`
            : `ตอนนี้ยังเชื่อม ${provider} ไม่ได้ ลองใหม่ภายหลัง`}
      </p>
      {session.email && (
        <p>
          บัญชีที่ใช้อยู่คือ <strong className="font-semibold">{session.email}</strong>
        </p>
      )}
      {!hasOther && canOpenAccount && (
        <ActionForm action="/sign-in/finish/connect" label="เชื่อมกับบัญชีนี้" />
      )}
      <ActionForm action="/sign-in/finish/skip" label="ไม่เชื่อม" variant="quiet" />
    </>
  )
}

function OpenChoice({
  pending,
  provider,
  canOpenAccount,
  problem,
}: {
  pending: Schemas['PendingProviderResponse']
  provider: string
  canOpenAccount: boolean
  problem: unknown
}) {
  if (pending.email && pending.emailHasAccount)
    return (
      <>
        <p>
          อีเมลนี้มีบัญชีแล้ว <strong className="font-semibold">{pending.email}</strong> เข้าสู่ระบบด้วยรหัสก่อน
          แล้วเลือกได้ว่าจะเชื่อม {provider} หรือไม่
        </p>
        <KnownEmailForm email={pending.email} label="ส่งรหัสไปที่อีเมลนี้" withProvider />
      </>
    )

  if (!canOpenAccount) return <OnlyOtherWays />

  if (pending.email)
    return (
      <>
        <p>
          เปิดบัญชีใหม่ด้วยอีเมล <strong className="font-semibold">{pending.email}</strong> ที่ {provider}{' '}
          ยืนยันแล้ว ครั้งต่อไปใช้ {provider} หรือรหัสทางอีเมลเข้าสู่ระบบก็ได้
        </p>
        <ActionForm action="/sign-in/finish/open" label="เปิดบัญชี" />
        <HasAccountLink />
      </>
    )

  return (
    <>
      <p>ใส่อีเมลเพื่อให้กลับเข้าบัญชีได้แม้ใช้ {provider} ไม่ได้ ถ้าอีเมลนั้นมีบัญชีอยู่แล้ว รหัสจะพาคุณเข้าบัญชีเดิม</p>
      <EmailForm problem={problem} withProvider />
      <div className="space-y-4 border-t pt-6">
        <p>ไม่ใส่อีเมลก็ได้ แต่ถ้าวันหนึ่งใช้ {provider} ไม่ได้ จะกลับเข้าบัญชีนี้ไม่ได้อีก และเราช่วยกู้ให้ไม่ได้</p>
        <ActionForm action="/sign-in/finish/open" label="เปิดบัญชีโดยไม่ใช้อีเมล" variant="quiet" />
      </div>
    </>
  )
}

/** While codes are off, only a provider is a way in, and an email can only come from one. */
function OpenChoiceWithoutCodes({
  pending,
  provider,
  canOpenAccount,
}: {
  pending: Schemas['PendingProviderResponse']
  provider: string
  canOpenAccount: boolean
}) {
  if (!canOpenAccount) return <OnlyOtherWays />

  const warning = `ถ้าวันหนึ่งใช้ ${provider} ไม่ได้ จะกลับเข้าบัญชีนี้ไม่ได้อีก และเราช่วยกู้ให้ไม่ได้ หลังเปิดบัญชี เชื่อมผู้ให้บริการอื่นไว้ด้วยได้`
  if (pending.email && pending.emailHasAccount)
    return (
      <>
        <p>
          อีเมลนี้มีบัญชีแล้ว <strong className="font-semibold">{pending.email}</strong>{' '}
          เข้าสู่ระบบด้วยผู้ให้บริการที่บัญชีนั้นใช้อยู่ก่อน แล้วเลือกได้ว่าจะเชื่อม {provider} หรือไม่
        </p>
        <a href="/sign-in" className={buttonVariants({ className: 'w-full' })}>
          เข้าสู่ระบบด้วยบัญชีเดิม
        </a>
        <div className="space-y-4 border-t pt-6">
          <p>หรือเปิดอีกบัญชีแยกจากบัญชีเดิม สองบัญชีรวมกันภายหลังไม่ได้ {warning}</p>
          <ActionForm
            action="/sign-in/finish/open"
            label="เปิดบัญชีใหม่โดยไม่ใช้อีเมล"
            variant="quiet"
            fields={{ withoutEmail: '1' }}
          />
        </div>
      </>
    )

  return (
    <>
      {pending.email ? (
        <p>
          เปิดบัญชีใหม่ด้วยอีเมล <strong className="font-semibold">{pending.email}</strong> ที่ {provider}{' '}
          ยืนยันแล้ว ครั้งต่อไปใช้ {provider} เข้าสู่ระบบ
        </p>
      ) : (
        <p>
          ครั้งต่อไปใช้ {provider} เข้าสู่ระบบ {warning}
        </p>
      )}
      <ActionForm action="/sign-in/finish/open" label="เปิดบัญชี" />
      <HasAccountLink />
    </>
  )
}

const OnlyOtherWays = () => (
  <>
    <p>ตอนนี้ยังเปิดบัญชีใหม่ไม่ได้ ถ้ามีบัญชีอยู่แล้ว เข้าสู่ระบบด้วยวิธีเดิมได้</p>
    <a href="/sign-in" className={buttonVariants({ className: 'w-full' })}>
      เข้าสู่ระบบด้วยวิธีอื่น
    </a>
  </>
)

const HasAccountLink = () => (
  <p>
    <a href="/sign-in" className={textLink}>
      มีบัญชีอยู่แล้ว
    </a>
  </p>
)
