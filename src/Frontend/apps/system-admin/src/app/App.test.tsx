import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, expect, test, vi } from 'vitest'
import { App } from './App'

const fetchMock = vi.fn<typeof fetch>()
const ok = () => Response.json({ name: 'origin', apiVersion: 'v1' })
const problem = () =>
  Response.json(
    { type: 'about:blank', title: 'Error', status: 500, code: 'unexpected', traceId: 'trace-1' },
    { status: 500 },
  )

beforeEach(() => {
  window.history.replaceState(null, '', '/')
  fetchMock.mockReset()
  vi.stubGlobal('fetch', fetchMock)
})

test('shows the portal name, then the API status', async () => {
  let respond: (response: Response) => void = () => {}
  fetchMock.mockReturnValue(new Promise((resolve) => (respond = resolve)))
  render(<App />)

  expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('พอร์ทัลผู้ดูแลระบบ')
  expect(screen.getByRole('status')).toHaveTextContent('กำลังตรวจสอบระบบ')

  respond(ok())
  expect(await screen.findByText('เชื่อมต่อระบบได้ (API v1)')).toBeVisible()
  expect(fetchMock.mock.calls[0]?.[0]).toBe('/api/v1/platform/status')
})

test('shows an error with its reference, and retries by keyboard without losing focus', async () => {
  const user = userEvent.setup()
  fetchMock.mockResolvedValueOnce(problem())
  render(<App />)

  const alert = await screen.findByRole('alert')
  expect(alert).toHaveTextContent('ติดต่อระบบไม่ได้')
  expect(alert).toHaveTextContent('trace-1')

  fetchMock.mockResolvedValueOnce(ok())
  await user.tab()
  await user.tab()
  expect(screen.getByRole('button', { name: 'ลองอีกครั้ง' })).toHaveFocus()
  await user.keyboard('{Enter}')

  expect(await screen.findByText('เชื่อมต่อระบบได้ (API v1)')).toBeVisible()
  expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  expect(screen.getByRole('button', { name: 'ตรวจสอบอีกครั้ง' })).toHaveFocus()
})

test('says when there are no tools yet', () => {
  fetchMock.mockResolvedValue(ok())
  render(<App />)
  expect(screen.getByRole('region', { name: 'เครื่องมือ' })).toHaveTextContent('ยังไม่มีเครื่องมือให้ใช้งาน')
})

test('shows a not-found page with a way back', async () => {
  const user = userEvent.setup()
  fetchMock.mockResolvedValue(ok())
  window.history.replaceState(null, '', '/missing')
  render(<App />)

  expect(screen.getByRole('heading', { name: 'ไม่พบหน้านี้' })).toBeVisible()
  await user.click(screen.getByRole('link', { name: 'กลับหน้าแรก' }))
  expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('พอร์ทัลผู้ดูแลระบบ')
})
