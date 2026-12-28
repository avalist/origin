import { ErrorAlert } from '@origin/account'
import { Button, Card, Spinner } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { useRef, useState } from 'react'
import { Link, useParams } from 'react-router'
import { BrandDetails } from './BrandDetails'
import { InviteOwnerForm } from './InviteOwnerForm'
import { OwnerInvitations } from './OwnerInvitations'
import { brandQuery } from './queries'

export function BrandPage() {
  const { id = '' } = useParams()
  return <Brand key={id} id={id} />
}

function Brand({ id }: { id: string }) {
  const brand = useQuery(brandQuery(id))
  const heading = useRef<HTMLHeadingElement>(null)
  const [notice, setNotice] = useState('')
  const { data } = brand

  // What was asked about may be gone from the screen afterwards, so focus goes to the top of the page.
  const done = (message: string) => {
    setNotice(message)
    heading.current?.focus()
  }

  return (
    <div className="space-y-8">
      <title>{`${data?.name ?? 'แบรนด์'} | Coffee Collective`}</title>
      <div className="space-y-3">
        <Link to="/brands" className="underline">
          แบรนด์ทั้งหมด
        </Link>
        <h1 ref={heading} tabIndex={-1} className="break-all">
          {data?.name ?? 'แบรนด์'}
        </h1>
        <p role="status" className="font-medium break-all">
          {notice}
        </p>
      </div>
      {brand.isError && (
        <div className="space-y-4">
          <ErrorAlert
            error={brand.error}
            hint={data && 'ข้อมูลด้านล่างเป็นข้อมูลก่อนหน้า และอาจไม่ตรงกับตอนนี้'}
          />
          <Button variant="quiet" loading={brand.isFetching} onClick={() => void brand.refetch()}>
            ลองอีกครั้ง
          </Button>
        </div>
      )}
      {brand.isPending && <Spinner>กำลังโหลดแบรนด์</Spinner>}
      {data && (
        <>
          <BrandDetails brand={data} onSaved={done} />
          <Card aria-labelledby="owner-heading" className="space-y-2">
            <h2 id="owner-heading">เจ้าของแบรนด์</h2>
            <p className="break-all">{data.ownerEmail ?? 'ยังไม่มีเจ้าของ'}</p>
          </Card>
          <OwnerInvitations brand={data} onDone={done} />
          <InviteOwnerForm brand={data} onInvited={done} />
        </>
      )}
    </div>
  )
}
