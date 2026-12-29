import { LoadState } from '@origin/account'
import { buttonVariants } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { ClipboardCheck } from 'lucide-react'
import { Link } from 'react-router'
import { verificationQuery } from './queries'
import { StatusFacts } from './StatusFacts'

/** For the page of a brand. Everything else is on the page that it links to. */
export function VerificationSummary({ brandId }: { brandId: string }) {
  const query = useQuery(verificationQuery(brandId))
  return (
    <>
      {(query.isPending || query.error) && (
        <div className="px-4 pb-4">
          <LoadState query={query} loading="กำลังโหลดการยืนยันแบรนด์" />
        </div>
      )}
      {query.data && <StatusFacts verification={query.data} />}
      <div className="px-4 pb-4">
        <Link
          to={`/brands/${brandId}/verification`}
          className={buttonVariants({ variant: 'quiet', size: 'small' })}
        >
          <ClipboardCheck />
          เปิดหน้าตรวจสอบแบรนด์
        </Link>
      </div>
    </>
  )
}
