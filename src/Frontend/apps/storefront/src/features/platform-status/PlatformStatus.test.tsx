import { act, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { startTransition } from 'react'
import { beforeEach, expect, test, vi } from 'vitest'
import { CheckAgain } from './CheckAgain'
import { PlatformStatus } from './PlatformStatus'

const refresh = vi.fn()
const fetchMock = vi.fn<typeof fetch>()

vi.mock('server-only', () => ({}))
vi.mock('next/headers', () => ({ headers: () => Promise.resolve(new Headers()) }))
vi.mock('next/server', () => ({ connection: () => Promise.resolve() }))
vi.mock('next/navigation', () => ({ useRouter: () => ({ refresh }) }))

beforeEach(() => {
  refresh.mockReset()
  fetchMock.mockReset()
  vi.stubGlobal('fetch', fetchMock)
  vi.spyOn(console, 'error').mockReset()
})

test('shows the API status', async () => {
  fetchMock.mockResolvedValue(Response.json({ name: 'origin', apiVersion: 'v1' }))
  render(await PlatformStatus())

  expect(screen.getByRole('status')).toHaveTextContent('เชื่อมต่อระบบได้ (API v1)')
  expect(screen.getByRole('button', { name: 'ตรวจสอบอีกครั้ง' })).toBeVisible()
})

test('shows a problem with its reference and logs it', async () => {
  fetchMock.mockResolvedValue(
    Response.json(
      { type: 'about:blank', title: 'Error', status: 500, code: 'unexpected', traceId: 'trace-1' },
      { status: 500 },
    ),
  )
  render(await PlatformStatus())

  expect(screen.getByRole('alert')).toHaveTextContent('รหัสอ้างอิง trace-1')
  expect(console.error).toHaveBeenCalledOnce()
})

test('shows an alert without a reference when the API cannot be reached', async () => {
  fetchMock.mockRejectedValue(new TypeError('fetch failed'))
  render(await PlatformStatus())

  expect(screen.getByRole('alert')).toHaveTextContent('ติดต่อระบบไม่ได้')
  expect(screen.queryByText(/รหัสอ้างอิง/)).not.toBeInTheDocument()
  expect(screen.getByRole('button', { name: 'ลองอีกครั้ง' })).toBeVisible()
})

test('checks again by keyboard, shows progress and ignores repeat presses', async () => {
  let finish: () => void = () => {}
  refresh.mockImplementation(() =>
    startTransition(() => new Promise<void>((resolve) => (finish = resolve))),
  )
  const user = userEvent.setup()
  render(<CheckAgain>ลองอีกครั้ง</CheckAgain>)

  await user.tab()
  await user.keyboard('{Enter}')
  expect(screen.getByRole('status')).toHaveTextContent('กำลังตรวจสอบระบบ')
  await user.keyboard('{Enter}')
  expect(refresh).toHaveBeenCalledOnce()

  await act(async () => {
    finish()
    await Promise.resolve()
  })
  expect(screen.queryByRole('status')).not.toBeInTheDocument()
  expect(screen.getByRole('button')).toHaveFocus()
})
