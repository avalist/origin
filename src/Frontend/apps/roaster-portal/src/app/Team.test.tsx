import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, expect, test } from 'vitest'
import { App } from './App'
import { access, fakeApi, member } from './fake-api'

const team = 'GET /api/v1/brand/team'
const invite = 'POST /api/v1/brand/team/invitations'
const staff = 'staff@example.test'
const waiting = 'waiting@example.test'
const rightsRoute = 'PUT /api/v1/brand/team/members/m-1/rights'

const invitation = {
  id: 'i-1',
  email: waiting,
  rights: [],
  status: 'pending',
  emailStatus: 'failed',
  expiresAt: '2027-01-04T00:00:00Z',
  createdAt: '2026-12-28T00:00:00Z',
}

beforeEach(() => window.history.replaceState(null, '', '/team'))

const button = (name: string) => screen.findByRole('button', { name })

function open() {
  const api = fakeApi('active')
  let members = [member('m-1', staff, ['reports.read'])]
  let invitations = [invitation]
  api.answer(team, () => ({ members, invitations }))
  render(<App />)
  return {
    api,
    user: userEvent.setup(),
    setMembers: (next: typeof members) => (members = next),
    setInvitations: (next: typeof invitations) => (invitations = next),
  }
}

test('staff see their rights and no way to the team', async () => {
  window.history.replaceState(null, '', '/')
  const api = fakeApi('active')
  api.answer('GET /api/v1/brand/access', () => access('staff', ['evidence.access']))
  render(<App />)

  expect(await screen.findByText(/เปิดหลักฐานส่วนตัว \(ข้อมูลอ่อนไหว\)/)).toBeVisible()
  expect(screen.queryByRole('link', { name: 'จัดการทีมงาน' })).not.toBeInTheDocument()
})

test('an owner sees on the home page that an invitation did not go out', async () => {
  window.history.replaceState(null, '', '/')
  const api = fakeApi('active')
  api.answer('GET /api/v1/brand/access', () => access('owner'))
  api.answer(team, () => ({ members: [member('m-1', staff)], invitations: [invitation] }))
  render(<App />)

  const summary = await screen.findByRole('region', { name: 'ทีมงาน' })
  expect(await within(summary).findByText('1 คำเชิญ')).toBeVisible()
  expect(within(summary).getByText('ส่งอีเมลไม่สำเร็จ 1')).toBeVisible()
})

test('shows what the server answers when the team is not for this person', async () => {
  const api = fakeApi('active')
  api.refuse(team, 403, 'permission_denied')
  render(<App />)

  expect(await screen.findByRole('alert')).toHaveTextContent('ไม่มีสิทธิ์')
  expect(screen.queryByRole('button', { name: 'ส่งคำเชิญ' })).not.toBeInTheDocument()
})

test('invites by keyboard with the chosen rights, and explains a limit', async () => {
  const { api, user } = open()
  api.answer(invite, () => ({ id: 'i-2', expiresAt: '2027-01-04T00:00:00Z' }))
  await user.click(await button('เชิญทีมงาน'))
  const address = screen.getByLabelText('อีเมลของทีมงาน')
  expect(address).toHaveFocus()
  await user.click(screen.getByRole('checkbox', { name: /เปิดหลักฐานส่วนตัว/ }))
  await user.type(address, 'new@example.test{Enter}')

  expect(await screen.findByText('บันทึกคำเชิญถึง new@example.test แล้ว')).toBeVisible()
  expect(api.bodies(invite)).toEqual([{ email: 'new@example.test', rights: ['evidence.access'] }])
  // Ready for the next person.
  expect(address).toHaveValue('')
  expect(address).toHaveFocus()

  api.refuse(invite, 409, 'team_limit')
  await user.type(address, 'more@example.test{Enter}')

  expect(await screen.findByRole('alert')).toHaveTextContent('ไม่เกิน 20 คน')
  expect(address).toHaveValue('more@example.test')

  await user.click(await button('ปิด'))
  expect(screen.getByRole('heading', { level: 1 })).toHaveFocus()
})

test('a change over a newer one is refused and shows the current rights', async () => {
  const { api, user, setMembers } = open()
  api.refuse(rightsRoute, 409, 'member_changed')
  await user.click(await button(`แก้สิทธิ์ – ${staff}`))
  const form = screen.getByRole('form', { name: `สิทธิ์ของ ${staff}` })
  const reports = within(form).getByRole('checkbox', { name: /ดูยอดรวม/ })
  const products = within(form).getByRole('checkbox', { name: /แก้ร่างสินค้า/ })
  setMembers([member('m-1', staff, ['products.manage'], 2)])
  await user.click(await button('บันทึกสิทธิ์'))

  expect(await screen.findByRole('alert')).toHaveTextContent('ถูกเปลี่ยนไปแล้ว')
  expect(products).toBeChecked()
  expect(reports).not.toBeChecked()

  api.succeed(rightsRoute)
  await user.click(reports)
  await user.click(await button('บันทึกสิทธิ์'))

  expect(await screen.findByText(`บันทึกสิทธิ์ของ ${staff} แล้ว`)).toBeVisible()
  expect(api.bodies(rightsRoute)).toEqual([
    { rights: ['reports.read'], version: 1 },
    { rights: ['products.manage', 'reports.read'], version: 2 },
  ])
})

test('removes a member only after asking with their name', async () => {
  const { api, user, setMembers } = open()
  const revoke = 'POST /api/v1/brand/team/members/m-1/revoke'
  api.succeed(revoke)
  const remove = await button(`นำออก – ${staff}`)
  await user.click(remove)
  expect(screen.getByRole('alertdialog', { name: `นำ ${staff} ออกจากทีมใช่ไหม` })).toBeVisible()
  await user.click(await button('ยกเลิก'))
  // Focus stays with the person, not at the top of the document.
  expect(remove).toHaveFocus()
  expect(api.calls(revoke)).toHaveLength(0)

  await user.click(remove)
  setMembers([])
  await user.click(await button('ยืนยันนำออก'))

  expect(await screen.findByText(`นำ ${staff} ออกแล้ว`)).toBeVisible()
  expect(screen.queryByText(staff)).not.toBeInTheDocument()
  expect(screen.getByRole('heading', { level: 1 })).toHaveFocus()
})

test('shows a failed email, sends again and withdraws after asking', async () => {
  const { api, user, setInvitations } = open()
  const resend = 'POST /api/v1/brand/team/invitations/i-1/resend'
  const revoke = 'POST /api/v1/brand/team/invitations/i-1/revoke'
  api.answer(resend, () => ({ id: 'i-1', expiresAt: '2027-01-05T00:00:00Z' }))
  api.succeed(revoke)
  expect(await screen.findByText(/ส่งอีเมลไม่สำเร็จ/)).toBeVisible()

  await user.click(await button(`ส่งอีกครั้ง – ${waiting}`))
  expect(await screen.findByText(`สร้างลิงก์ใหม่ให้ ${waiting} แล้ว`)).toBeVisible()

  await user.click(await button(`ยกเลิกคำเชิญ – ${waiting}`))
  setInvitations([])
  await user.click(await button('ยืนยันยกเลิกคำเชิญ'))

  expect(await screen.findByText('ไม่มีคำเชิญที่รออยู่')).toBeVisible()
  expect(api.calls(resend)).toHaveLength(1)
  expect(api.calls(revoke)).toHaveLength(1)
})
