import { buttonVariants } from '@origin/ui'
import { signInFrom, type AccountPage } from '../../shared/account-pages'

/** Stands where a change would be while the sign-in is not fresh. */
export const ConfirmFirst = ({ page, change }: { page: AccountPage; change: string }) => (
  <div className="space-y-4 rounded-plate border border-input bg-background p-4">
    <p>คุณเข้าสู่ระบบไว้นานกว่า 15 นาทีแล้ว ยืนยันว่าเป็นคุณก่อน{change}</p>
    <a href={signInFrom(page)} className={buttonVariants({ className: 'w-full' })}>
      ยืนยันว่าเป็นคุณ
    </a>
  </div>
)
