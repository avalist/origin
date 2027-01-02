import { render, screen, within } from '@testing-library/react'
import { expect, test } from 'vitest'
import { HomePage } from './HomePage'
import { pickLaunches } from './launches'
import type { Campaigns } from './load-campaigns'
import type { NewReleases } from './load-products'

/** 1 January 2027, just after midnight in Bangkok and still the day before in UTC. */
const now = new Date('2026-12-31T17:30:00Z')
const noCampaigns: Campaigns = { launches: [], featured: [], spotlight: null, season: null }

const paid = (title: string, primaryTaste = 'fresh'): Campaigns['featured'][number] => ({
  id: title,
  brandId: 'brand',
  slug: 'rong-khua',
  brandName: 'โรงคั่ว',
  title,
  category: 'coffee',
  primaryTaste,
  notes: 'ส้ม',
  coverImageId: 'cover',
})
const release = (title: string, firstPublishedAt: string): NewReleases['items'][number] => ({
  ...paid(title),
  lowestPriceThb: '250',
  pricesDiffer: false,
  availability: 'available',
  firstPublishedAt,
})

const open = (campaigns: Campaigns, newest: NewReleases['items'] = []) =>
  render(
    <HomePage
      scenes={[]}
      shops={[]}
      shopTotal={0}
      days={pickLaunches(newest, campaigns.launches, now)}
      newest={newest}
      campaigns={campaigns}
    />,
  )
const stage = () => within(screen.getByRole('region', { name: 'เจ็ดวันนี้มีอะไรเปิดตัว' }))
const dayNames = () =>
  stage()
    .getAllByRole('radio')
    .map((day) => day.closest('label')!.textContent)

test('a launch takes its day with the label, open and closed, and its product stands there only', () => {
  const launched = paid('กาแฟเปิดตัว')
  open({ ...noCampaigns, launches: [{ firstDay: '2027-01-01', product: launched }] }, [
    release('กาแฟวันนี้', '2026-12-31T17:10:00Z'),
    release('กาแฟเมื่อวาน', '2026-12-31T05:00:00Z'),
    { ...release('กาแฟเปิดตัว', '2026-12-29T05:00:00Z'), id: launched.id },
  ])

  const [yesterday, today, ...others] = dayNames()
  expect(others).toEqual([])
  expect(yesterday).toContain('กาแฟเมื่อวาน')
  expect(yesterday).not.toContain('สปอนเซอร์')
  expect(today).toMatch(/1 มกราคม.*กาแฟเปิดตัว.*สปอนเซอร์/)
  expect(stage().getByRole('radio', { name: /กาแฟเปิดตัว/ })).toBeChecked()

  const scene = stage().getByRole('heading', { name: 'กาแฟเปิดตัว' }).parentElement!
  expect(within(scene).getByText('สปอนเซอร์')).toBeVisible()
  // The one that made room is still in the row of newest products.
  const row = within(screen.getByRole('region', { name: 'มาใหม่จากทุกแบรนด์' }))
  expect(row.getByText('กาแฟวันนี้')).toBeVisible()
})

test('a featured product and a spotlight stand in places of their own with the label', () => {
  open({
    ...noCampaigns,
    featured: [paid('กาแฟหอมหวาน', 'sweet')],
    spotlight: {
      brand: { slug: 'rong-khua', name: 'โรงคั่ว', province: 'น่าน' },
      imageId: 'photo',
      imageAlt: 'คนคั่วกาแฟ',
      text: 'เราคั่ววันต่อวัน',
      products: [paid('กาแฟแนะนำ')],
    },
  })

  const featured = within(screen.getByRole('region', { name: 'สินค้าสปอนเซอร์ในรสที่เลือก' }))
  expect(featured.getByText('สปอนเซอร์')).toBeVisible()
  expect(featured.getByRole('link', { name: 'กาแฟหอมหวาน' })).toHaveAttribute(
    'href',
    '/rong-khua/products/กาแฟหอมหวาน',
  )
  const spotlight = within(screen.getByRole('region', { name: 'โรงคั่ว' }))
  expect(spotlight.getByText('สปอนเซอร์')).toBeVisible()
  expect(spotlight.getByText('เราคั่ววันต่อวัน')).toBeVisible()
  expect(spotlight.getByRole('img', { name: 'คนคั่วกาแฟ' })).toHaveAttribute(
    'src',
    '/api/v1/public/brands/brand/storefront/images/photo',
  )
  expect(spotlight.getByRole('link', { name: 'กาแฟแนะนำ' })).toBeVisible()
  expect(spotlight.getByRole('link', { name: 'ไปหน้าร้านโรงคั่ว' })).toHaveAttribute(
    'href',
    '/rong-khua',
  )
})

test('without campaigns the stage shows normal products and the other places are left out', () => {
  open(noCampaigns, [release('กาแฟวันนี้', '2026-12-31T17:10:00Z')])

  expect(dayNames()).toEqual([expect.stringContaining('กาแฟวันนี้')])
  expect(screen.queryByText('สปอนเซอร์')).not.toBeInTheDocument()
  expect(screen.queryByRole('region', { name: /สปอนเซอร์/ })).not.toBeInTheDocument()
})
