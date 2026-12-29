import { Facts } from '@origin/ui'
import type { ReactNode } from 'react'
import { categoryName } from '../../shared/labels'
import { detailFields, sellerRoleName, sellerTypeName, type Part } from './labels'
import type { Details } from './queries'

/** What one detail says, in words. */
export function detailText(field: keyof Details, details: Details) {
  switch (field) {
    case 'sellerType':
      return details.sellerType && sellerTypeName(details.sellerType)
    case 'categories':
      return details.categories.map(categoryName).join(' · ')
    case 'roles':
      return details.roles.map(sellerRoleName).join(' · ')
    case 'fullAddressIsPublic':
      return details.fullAddressIsPublic ? 'แสดงที่อยู่เต็มต่อสาธารณะ' : 'แสดงเฉพาะอำเภอ/เขตและจังหวัด'
    default:
      return details[field]
  }
}

export const DetailsFacts = ({ details, part }: { details: Details; part: Part }) => (
  <Facts
    items={Object.entries(detailFields)
      .filter(
        ([key, field]) =>
          field.part === part && (key !== 'registrationNumber' || details.sellerType !== 'person'),
      )
      .map(([key, field]): [string, ReactNode] => [
        field.name,
        detailText(key as keyof Details, details) || (
          <span className="text-muted-foreground">
            {field.isOptional ? 'ไม่ได้กรอก' : 'ยังไม่ได้กรอก'}
          </span>
        ),
      ])}
  />
)
