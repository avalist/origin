import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, expect, test } from 'vitest'
import { App } from './App'
import { fakeApi } from './fake-api'
import { brand, control, controls, failedWork, notice, page, paused, review } from './test-data'

beforeEach(() => window.history.replaceState(null, '', '/'))

test('the home page lists the work that waits, and leads to it', async () => {
  const api = fakeApi('active')
  api.answer('GET /api/v1/admin/stage-controls', () =>
    controls([control('visitor_events', paused), control('consumer_accounts')]),
  )
  api.answer('GET /api/v1/admin/failed-work', () => page([failedWork()], 'next'))
  api.answer('GET /api/v1/admin/brands', () =>
    page([
      brand({ ownerState: 'expired' }),
      brand({ id: 'b-2', name: 'Slow Hill', ownerState: 'active' }),
    ]),
  )
  api.answer('GET /api/v1/admin/notices', () =>
    page([notice(), notice({ id: 'notice-2', readAt: '2026-12-28T04:00:00Z' })]),
  )
  api.answer('GET /api/v1/admin/reviews', () =>
    page([review(), review({ id: 'channel-1', kind: 'channel' })]),
  )
  render(<App />)
  const user = userEvent.setup()

  expect(await screen.findByText('เชื่อมต่อระบบได้ (API v1)')).toBeVisible()
  const work = within(await screen.findByRole('table', { name: 'งานที่ต้องดู' }))
  for (const [name, href, text] of [
    // One brand waits for two things, and is named once.
    ['แบรนด์และช่องทางที่รอตรวจสอบ', '/reviews', 'ดอยสูง2 รายการ'],
    ['กิจกรรมที่หยุดชั่วคราว', '/stage-controls', 'การเก็บข้อมูลการใช้งานของผู้เยี่ยมชม1 รายการ'],
    // More is waiting than what is loaded.
    ['งานเบื้องหลังที่ล้มเหลวหรือถูกกักไว้', '/failed-work', 'อย่างน้อย 1'],
    ['คำเชิญเจ้าของแบรนด์ที่หมดอายุ', '/brands?owner=expired', 'ดอยสูง1 รายการ'],
    ['การแจ้งเตือนที่ยังไม่ได้อ่าน', '/notices', '1 รายการ'],
  ] as const) {
    expect(await work.findByRole('link', { name })).toHaveAttribute('href', href)
    expect(work.getByRole('row', { name: new RegExp(name) })).toHaveTextContent(text)
  }

  await user.click(work.getByRole('link', { name: 'คำเชิญเจ้าของแบรนด์ที่หมดอายุ' }))
  const brands = await screen.findByRole('table', { name: 'แบรนด์ทั้งหมด' })
  expect(within(brands).getAllByRole('link')).toHaveLength(1)
  expect(within(brands).getByRole('link', { name: 'ดอยสูง' })).toBeVisible()
})

test('what cannot be checked is said, and can be tried again by keyboard', async () => {
  const api = fakeApi('active')
  api.fail('GET /api/v1/platform/status')
  api.fail('GET /api/v1/admin/failed-work')
  render(<App />)
  const user = userEvent.setup()

  const alert = await screen.findByRole('alert')
  expect(alert).toHaveTextContent('ติดต่อระบบไม่ได้')
  expect(alert).toHaveTextContent('trace-1')
  expect(await screen.findByText('ตรวจสอบไม่ได้')).toBeVisible()
  // Nothing may claim that no work waits while a part of it is unknown.
  expect(screen.queryByText('ไม่มีงานที่ต้องดูตอนนี้')).not.toBeInTheDocument()

  api.recover('GET /api/v1/admin/failed-work')
  await user.click(screen.getByRole('button', { name: /^ลองอีกครั้ง – งานเบื้องหลัง/ }))
  expect(await screen.findByText('ไม่มีงานที่ต้องดูตอนนี้')).toBeVisible()

  api.recover('GET /api/v1/platform/status')
  screen.getByRole('button', { name: 'ลองอีกครั้ง' }).focus()
  await user.keyboard('{Enter}')
  expect(await screen.findByText('เชื่อมต่อระบบได้ (API v1)')).toBeVisible()
  expect(screen.getByRole('button', { name: 'ตรวจสอบอีกครั้ง' })).toHaveFocus()
})

test('shows a not-found page with a way back', async () => {
  window.history.replaceState(null, '', '/missing')
  fakeApi('active')
  render(<App />)

  expect(await screen.findByRole('heading', { name: 'ไม่พบหน้านี้' })).toBeVisible()
  await userEvent.click(screen.getByRole('link', { name: 'กลับหน้าแรก' }))
  expect(await screen.findByRole('heading', { level: 1, name: 'พอร์ทัลผู้ดูแลระบบ' })).toBeVisible()
})
