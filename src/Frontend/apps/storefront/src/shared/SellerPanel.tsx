import type { components } from '@origin/api-client'
import { categoryName } from '@origin/storefront-view'
import { VerifiedBadge } from '@origin/ui'
import type { ReactNode } from 'react'

const day = new Intl.DateTimeFormat('th-TH', { dateStyle: 'medium', timeZone: 'Asia/Bangkok' })

const roleNames: Record<string, string> = {
  maker: 'ผู้ผลิต',
  importer: 'ผู้นำเข้า',
  reseller: 'ผู้จำหน่ายต่อ',
}

/** Who sells here, as an operator approved it. */
export function SellerPanel({ seller }: { seller: components['schemas']['PublicSeller'] }) {
  const { address, publicEmail, publicPhone } = seller
  const facts: [label: string, value: ReactNode][] = [
    ['ผู้ขายตามกฎหมาย', seller.legalName],
    ['บทบาท', names(seller.roles, (code) => roleNames[code])],
    ['หมวดสินค้า', names(seller.categories, categoryName)],
    [
      'ที่ตั้ง',
      [
        address?.addressLine,
        address?.subdistrict,
        seller.district,
        seller.province,
        address?.postalCode,
      ]
        .filter(Boolean)
        .join(' '),
    ],
    [
      'อีเมล',
      publicEmail && (
        <a key="email" href={`mailto:${publicEmail}`} className="underline underline-offset-4">
          {publicEmail}
        </a>
      ),
    ],
    [
      'โทรศัพท์',
      publicPhone && (
        <a
          key="phone"
          href={`tel:${publicPhone.replace(/[^+\d]/g, '')}`}
          className="underline underline-offset-4"
        >
          {publicPhone}
        </a>
      ),
    ],
  ]
  return (
    <section
      aria-labelledby="seller-heading"
      className="grid gap-x-[clamp(2.5rem,6vw,6rem)] gap-y-7 rounded-panel bg-card px-[clamp(1.25rem,5vw,5rem)] py-[clamp(2.75rem,6vw,5.5rem)] text-foreground lg:grid-cols-[5fr_7fr]"
    >
      <div className="space-y-5">
        <h2
          id="seller-heading"
          className="text-[clamp(1.75rem,3vw,2.5rem)] leading-[1.35] font-medium"
        >
          ใครอยู่หลังร้านนี้
        </h2>
        <VerifiedBadge
          checkedOn={day.format(new Date(seller.checkedAt))}
          className="m-0 bg-transparent p-0"
        />
      </div>
      <dl className="divide-y">
        {facts
          .filter(([, value]) => Boolean(value))
          .map(([label, value]) => (
            <div
              key={label}
              className="gap-6 py-5 first:pt-0 last:pb-0 md:grid md:grid-cols-[9rem_minmax(0,1fr)]"
            >
              <dt className="text-muted-foreground">{label}</dt>
              <dd className="text-[1.2rem] leading-[1.6] font-medium wrap-anywhere">{value}</dd>
            </div>
          ))}
      </dl>
    </section>
  )
}

/** A code without a name is left out, because consumers cannot read codes. */
const names = (codes: string[], nameOf: (code: string) => string | undefined) =>
  codes.map(nameOf).filter(Boolean).join(' · ')
