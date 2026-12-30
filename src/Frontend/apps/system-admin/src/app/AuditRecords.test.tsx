import { focusManager } from '@tanstack/react-query'
import { act, fireEvent, render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { App } from './App'
import { fakeApi } from './fake-api'
import { brandId, page } from './test-data'

const all = 'GET /api/v1/admin/audit-records'
const record = {
  id: 'record-1',
  occurredAt: '2026-12-28T03:00:00Z',
  actorType: 'operator',
  actorId: 'operator-1',
  action: 'brand.changed',
  targetType: 'brand',
  targetId: brandId,
  scopeType: null,
  scopeId: null,
  outcome: 'success',
  reason: null,
  changes: { name: { from: 'ดอยสูง', to: 'ดอยสูงใหม่' } },
  traceId: 'trace-9',
}

beforeEach(() => window.history.replaceState(null, '', '/audit-records'))
afterEach(() => {
  focusManager.setFocused(undefined)
  vi.useRealTimers()
})

const reads = (api: ReturnType<typeof fakeApi>) =>
  api.sent.map(({ route }) => route).filter((route) => route.startsWith(all))
const setDate = (label: string, value: string) =>
  fireEvent.change(screen.getByLabelText(label), { target: { value } })

test('a search is kept in the address, covers whole days in Thailand, and Back undoes it', async () => {
  const api = fakeApi('active')
  api.answer(all, () => page([record, { ...record, id: 'record-2', action: 'audit.read' }]))
  const filtered = `${all}?${new URLSearchParams({
    Action: 'brand.changed',
    From: '2026-11-30T17:00:00.000Z',
    To: '2026-12-31T17:00:00.000Z',
  })}`
  api.answer(filtered, () => page([record]))
  render(<App />)
  const user = userEvent.setup()
  await user.click(await screen.findByRole('button', { name: 'แก้ไขข้อมูลแบรนด์' }))
  expect(screen.getByText('ดอยสูง → ดอยสูงใหม่')).toBeVisible()

  await user.selectOptions(screen.getByLabelText('เหตุการณ์'), 'แก้ไขข้อมูลแบรนด์')
  setDate('ตั้งแต่วันที่', '2026-12-01')
  setDate('ถึงวันที่', '2026-12-31')
  await user.click(screen.getByRole('button', { name: 'ค้นหา' }))

  await waitFor(() => expect(reads(api)).toEqual([all, filtered]))
  expect(window.location.search).toBe('?action=brand.changed&from=2026-12-01&to=2026-12-31')
  await waitFor(() =>
    expect(screen.queryByRole('button', { name: 'เปิดดูบันทึกการตรวจสอบ' })).toBeNull(),
  )

  act(() => window.history.back())
  expect(await screen.findByRole('button', { name: 'เปิดดูบันทึกการตรวจสอบ' })).toBeVisible()
  expect(screen.getByLabelText('เหตุการณ์')).toHaveValue('')
})

test('product changes are named, and products can be chosen in the filters', async () => {
  const api = fakeApi('active')
  const actions = [
    ['product.created', 'สร้างแบบร่างสินค้า'],
    ['product.edited', 'แก้ไขแบบร่างสินค้า'],
    ['product.image_attached', 'เพิ่มภาพสินค้า'],
    ['product.image_removed', 'นำภาพสินค้าออก'],
  ] as const
  api.answer(all, () =>
    page(actions.map(([action]) => ({ ...record, id: action, action, targetType: 'product' }))),
  )
  render(<App />)

  for (const [, name] of actions) {
    expect(await screen.findByRole('button', { name })).toBeVisible()
    expect(screen.getByRole('option', { name })).toBeInTheDocument()
  }
  expect(screen.getByRole('option', { name: 'สินค้า' })).toHaveValue('product')
})

test('days in the wrong order are pointed out and nothing is read', async () => {
  const api = fakeApi('active')
  api.answer(all, () => page([]))
  render(<App />)
  await screen.findByText('ไม่พบบันทึกที่ตรงกับตัวกรอง')
  setDate('ตั้งแต่วันที่', '2026-12-31')
  setDate('ถึงวันที่', '2026-12-01')
  await userEvent.click(screen.getByRole('button', { name: 'ค้นหา' }))

  expect(await screen.findByText('ต้องเป็นวันเดียวกับวันเริ่มหรือหลังจากนั้น')).toBeVisible()
  expect(reads(api)).toEqual([all])
})

test('reads again only when asked, because every read is recorded', async () => {
  vi.useFakeTimers({ shouldAdvanceTime: true })
  const api = fakeApi('active')
  api.answer(all, () => page([record]))
  render(<App />)
  await screen.findByRole('table', { name: 'บันทึกการตรวจสอบ' })

  await act(() => vi.advanceTimersByTimeAsync(130_000))
  act(() => {
    focusManager.setFocused(false)
    focusManager.setFocused(true)
  })
  // The menu does keep itself up to date, which shows that the time has passed.
  await waitFor(() =>
    expect(api.calls('GET /api/v1/admin/notices').length).toBeGreaterThanOrEqual(3),
  )
  expect(reads(api)).toHaveLength(1)

  fireEvent.click(screen.getByRole('button', { name: 'โหลดรายการล่าสุด' }))
  await waitFor(() => expect(reads(api)).toHaveLength(2))
})
