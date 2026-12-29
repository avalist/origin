import { useQuery } from '@tanstack/react-query'
import { useParams } from 'react-router'
import { brandQuery } from '../features/brands/queries'
import { VerificationPage } from '../features/verification/VerificationPage'

/** Joins two features: the name comes from the brand, and the rest from its verification. */
export function BrandVerificationPage() {
  const { id = '' } = useParams()
  const brand = useQuery(brandQuery(id))
  return <VerificationPage key={id} brandId={id} brandName={brand.data?.name ?? 'แบรนด์'} />
}
