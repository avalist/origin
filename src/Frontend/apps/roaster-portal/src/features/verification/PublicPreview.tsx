import { LoadState } from '@origin/account'
import { Facts, Panel, VerifiedBadge } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { categoryName, channelTypeName, formatDay } from '../../shared/labels'
import { sellerRoleName } from './labels'
import { previewQuery, type PublicFacts } from './queries'

/** What consumers may see now, which is never a draft. */
export function PublicPreview() {
  const query = useQuery(previewQuery)
  const { data } = query
  return (
    <Panel flush title="ตัวอย่างข้อมูลสาธารณะ">
      {(query.isPending || query.error) && (
        <div className="px-4 pb-4">
          <LoadState query={query} loading="กำลังโหลดตัวอย่าง" />
        </div>
      )}
      {data &&
        (data.facts ? (
          <Shown facts={data.facts} />
        ) : (
          <p className="px-4 pb-4">
            ยังไม่มีข้อมูลสาธารณะ ข้อมูลและป้ายตรวจสอบจะแสดงเมื่อแบรนด์มีผลอนุมัติที่ยังใช้ได้
          </p>
        ))}
    </Panel>
  )
}

function Shown({ facts }: { facts: PublicFacts }) {
  const { address, channels } = facts
  return (
    <>
      <VerifiedBadge checkedOn={formatDay(facts.checkedAt)} />
      <Facts
        items={[
          ['ชื่อแบรนด์', facts.publicName],
          ['ผู้ขายตามกฎหมาย', facts.legalName],
          ['หมวดสินค้า', facts.categories.map(categoryName).join(' · ')],
          ['บทบาท', facts.roles.map(sellerRoleName).join(' · ')],
          [
            'ที่ตั้ง',
            [
              address?.addressLine,
              address?.subdistrict,
              facts.district,
              facts.province,
              address?.postalCode,
            ]
              .filter(Boolean)
              .join(' '),
          ],
          ['อีเมล', facts.publicEmail ?? 'ไม่แสดง'],
          ['โทรศัพท์', facts.publicPhone ?? 'ไม่แสดง'],
          [
            'ช่องทางที่ตรวจแล้ว',
            channels.length > 0 ? (
              <ul key="channels" className="space-y-1">
                {channels.map((channel) => (
                  <li key={`${channel.type} ${channel.address}`}>
                    {channelTypeName(channel.type)}: {channel.address}
                    <span className="block text-sm text-muted-foreground">
                      ตรวจเมื่อ {formatDay(channel.checkedAt)}
                    </span>
                  </li>
                ))}
              </ul>
            ) : (
              'ไม่มี'
            ),
          ],
        ]}
      />
    </>
  )
}
