import type { components } from '@origin/api-client'
import { Button } from '@origin/ui'
import { ConsumerFrame } from '../../shared/ConsumerFrame'
import { ActionForm, ProblemAlert, textLink } from '../../shared/consumer-forms'
import { providerName } from '../../shared/providers'
import { SavedLinks } from '../../shared/SavedLinks'
import { ConfirmFirst } from './ConfirmFirst'

type Schemas = components['schemas']

/** What `?done=` can say. Anyone can write something else into the address. */
const results = new Map<unknown, string>([
  ['email', 'บันทึกอีเมลแล้ว'],
  ['disconnected', 'เลิกเชื่อมแล้ว'],
])

const cannotReturn = 'จะกลับเข้าบัญชีนี้ไม่ได้อีก และเราช่วยกู้ให้ไม่ได้'

export const AccountPage = ({
  session,
  signIn: { canOpenAccount, providers },
  problem,
  done,
}: {
  session: Schemas['ConsumerSessionResponse']
  signIn: Schemas['ConsumerSignInResponse']
  problem: unknown
  done: unknown
}) => {
  const result = results.get(done)
  const canAdd = session.isFresh && canOpenAccount
  // One that is connected stays in the list, also if it is no longer set up.
  const listed = [...new Set([...providers, ...session.providers])]
  const names = session.providers.map(providerName).join(' หรือ ')
  const { emailCodes } = session
  return (
    <ConsumerFrame title="บัญชีของฉัน">
      <ProblemAlert problem={problem} />
      {result && (
        <p role="status" className="rounded-plate bg-background p-4 font-medium">
          {result}
        </p>
      )}
      {!session.isFresh && (
        <ConfirmFirst
          page="/account"
          change={emailCodes ? 'เปลี่ยนอีเมล ผู้ให้บริการ หรือลบบัญชี' : 'เปลี่ยนผู้ให้บริการหรือลบบัญชี'}
        />
      )}
      {!canOpenAccount && (
        <p>
          {emailCodes
            ? 'ตอนนี้ยังเพิ่มหรือเปลี่ยนอีเมล และเชื่อมผู้ให้บริการเพิ่มไม่ได้'
            : 'ตอนนี้ยังเชื่อมผู้ให้บริการเพิ่มไม่ได้'}
        </p>
      )}

      <section className="space-y-1 border-t pt-6">
        <h2 className="text-title font-semibold">สิ่งที่ติดตามและบันทึก</h2>
        <SavedLinks />
      </section>

      <section className="space-y-3 border-t pt-6">
        <h2 className="text-title font-semibold">อีเมล</h2>
        {session.email ? (
          <p className="font-medium break-words">{session.email}</p>
        ) : (
          <p>
            <strong className="font-semibold">บัญชีนี้ไม่มีอีเมล</strong>
            {emailCodes && ` ถ้าวันหนึ่งใช้ ${names} ไม่ได้ ${cannotReturn}`}
          </p>
        )}
        {emailCodes && canAdd && (
          <p>
            <a href="/account/email" className={textLink}>
              {session.email ? 'เปลี่ยนอีเมล' : 'เพิ่มอีเมล'}
            </a>
          </p>
        )}
      </section>

      {listed.length > 0 && (
        <section className="space-y-3 border-t pt-6">
          <h2 className="text-title font-semibold">เข้าสู่ระบบด้วยบัญชีอื่น</h2>
          {!emailCodes && session.providers.length === 1 && (
            <p>
              <strong className="font-semibold">บัญชีนี้เข้าได้ด้วย {names} ทางเดียว</strong> ถ้าวันหนึ่งใช้ไม่ได้{' '}
              {cannotReturn}
              {canOpenAccount && listed.length > 1 && ' เชื่อมผู้ให้บริการอื่นไว้ด้วยจะปลอดภัยกว่า'}
            </p>
          )}
          <ul className="divide-y">
            {listed.map((provider) => {
              const isConnected = session.providers.includes(provider)
              const canChange = isConnected
                ? session.isFresh && providers.includes(provider)
                : canAdd
              return (
                <li
                  key={provider}
                  className="flex min-h-16 flex-wrap items-center justify-between gap-x-4 gap-y-2 py-2"
                >
                  <span>
                    <span className="font-medium">{providerName(provider)}</span>{' '}
                    <span className="text-muted-foreground">
                      {isConnected ? 'เชื่อมแล้ว' : 'ยังไม่เชื่อม'}
                    </span>
                  </span>
                  {canChange && <ProviderForm provider={provider} isConnected={isConnected} />}
                </li>
              )
            })}
          </ul>
        </section>
      )}

      <section className="space-y-3 border-t pt-6">
        <h2 className="text-title font-semibold">ออกจากระบบ</h2>
        <ActionForm action="/account/sign-out" label="ออกจากระบบ" variant="quiet" />
        <ActionForm
          action="/account/sign-out-everywhere"
          label="ออกจากระบบทุกอุปกรณ์"
          variant="quiet"
        />
      </section>

      <p className="border-t pt-6">
        <a href="/account/delete" className={textLink}>
          ลบบัญชี
        </a>
      </p>
    </ConsumerFrame>
  )
}

/** Connecting leads to the provider first, and asks again after returning. */
const ProviderForm = ({ provider, isConnected }: { provider: string; isConnected: boolean }) => {
  const label = isConnected ? 'เลิกเชื่อม' : 'เชื่อม'
  return (
    <form action={isConnected ? '/account/disconnect' : '/sign-in/provider'} method="post">
      {!isConnected && <input type="hidden" name="return" value="/account" />}
      <Button
        type="submit"
        variant="quiet"
        name="provider"
        value={provider}
        aria-label={`${label} ${providerName(provider)}`}
      >
        {label}
      </Button>
    </form>
  )
}
