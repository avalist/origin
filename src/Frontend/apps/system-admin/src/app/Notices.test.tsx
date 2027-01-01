import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, expect, test } from 'vitest'
import { App } from './App'
import { fakeApi } from './fake-api'
import { brandId, notice, page } from './test-data'

const read = 'POST /api/v1/admin/notices/notice-1/read'
const unreadLink = { name: 'การแจ้งเตือน มีรายการที่ยังไม่ได้อ่าน' }

beforeEach(() => window.history.replaceState(null, '', '/notices'))

function open() {
  const api = fakeApi('active')
  const server = { notice: notice() }
  api.answer('GET /api/v1/admin/notices', () => page([server.notice]))
  render(<App />)
  return { api, server, user: userEvent.setup() }
}

test('reading a notice clears the mark in the menu only once it is marked as read', async () => {
  const { api, server, user } = open()
  api.answer(read, () => {
    server.notice = notice({ readAt: '2026-12-28T04:00:00Z' })
    return new Response(null, { status: 204 })
  })

  await user.click(await screen.findByRole('button', { name: /^หยุดกิจกรรมแล้ว/ }))
  expect(screen.getByRole('heading', { name: 'หยุดกิจกรรมแล้ว' })).toHaveFocus()
  expect(screen.getByText('บัญชีผู้บริโภคหยุดชั่วคราว')).toBeVisible()
  expect(screen.getByRole('link', unreadLink)).toBeVisible()
  await user.click(screen.getByRole('button', { name: 'ทำเครื่องหมายว่าอ่านแล้ว' }))

  expect(await screen.findByRole('heading', { name: 'อ่านแล้ว' })).toBeVisible()
  expect(screen.getByRole('link', { name: 'การแจ้งเตือน' })).toBeVisible()
  expect(screen.queryByText('มีรายการที่ยังไม่ได้อ่าน')).not.toBeInTheDocument()
  expect(screen.getByRole('status')).toHaveTextContent('ทำเครื่องหมายว่าอ่านแล้ว')
})

test('a notice stays unread when that could not be saved', async () => {
  // The address opens the notice.
  window.history.replaceState(null, '', '/notices?notice=notice-1')
  const { api, user } = open()
  api.fail(read)

  await user.click(await screen.findByRole('button', { name: 'ทำเครื่องหมายว่าอ่านแล้ว' }))

  expect(await screen.findByRole('alert')).toHaveTextContent('ทำรายการไม่สำเร็จ')
  expect(screen.getByRole('link', unreadLink)).toBeVisible()
  expect(screen.getByRole('button', { name: 'ทำเครื่องหมายว่าอ่านแล้ว' })).toBeEnabled()
})

test('a notice about a brand leads to its verification', async () => {
  window.history.replaceState(null, '', '/notices?notice=notice-1')
  const { server } = open()
  server.notice = notice({ title: 'มีแบรนด์รอการตรวจสอบ', brandId })

  expect(await screen.findByRole('link', { name: 'เปิดหน้าตรวจสอบแบรนด์' })).toHaveAttribute(
    'href',
    `/brands/${brandId}/verification`,
  )
})

test('a notice about a campaign leads to those that wait', async () => {
  window.history.replaceState(null, '', '/notices?notice=notice-1')
  const { server } = open()
  server.notice = notice({
    title: 'มีแคมเปญรอการตรวจสอบ',
    activity: 'campaigns',
    template: 'campaign_submitted',
    brandId,
  })

  expect(await screen.findByRole('link', { name: 'เปิดรายการแคมเปญ' })).toHaveAttribute(
    'href',
    '/campaigns',
  )
})

test('a notice about a campaign with a new version leads to those to approve again', async () => {
  window.history.replaceState(null, '', '/notices?notice=notice-1')
  const { server } = open()
  server.notice = notice({
    title: 'มีแคมเปญต้องอนุมัติอีกครั้ง',
    activity: 'campaigns',
    template: 'campaign_outdated',
    brandId,
  })

  expect(await screen.findByRole('link', { name: 'เปิดรายการแคมเปญ' })).toHaveAttribute(
    'href',
    '/campaigns?filter=outdated',
  )
})
