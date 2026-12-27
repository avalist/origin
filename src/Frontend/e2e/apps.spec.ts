import AxeBuilder from '@axe-core/playwright'
import { expect, test, type Page } from '@playwright/test'

const apps = [
  { name: 'storefront', url: 'http://localhost:3000', heading: 'หน้าร้าน' },
  { name: 'roaster-portal', url: 'http://localhost:3001', heading: 'พอร์ทัลโรงคั่ว' },
  { name: 'system-admin', url: 'http://localhost:3002', heading: 'พอร์ทัลผู้ดูแลระบบ' },
]
const storefront = apps[0]!
const portals = apps.slice(1)

const connected = (page: Page) => page.getByText('เชื่อมต่อระบบได้ (API v1)')

async function expectAccessible(page: Page) {
  const { violations } = await new AxeBuilder({ page })
    .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'])
    .analyze()
  expect(violations).toEqual([])
}

for (const app of apps) {
  test(`${app.name} shows its name and reaches the API`, async ({ page }) => {
    const problems: string[] = []
    const hosts = new Set<string>()
    page.on('pageerror', (error) => problems.push(error.message))
    page.on('console', (message) => {
      if (message.type() === 'error') problems.push(message.text())
    })
    page.on('request', (request) => hosts.add(new URL(request.url()).host))

    await page.goto(app.url)

    await expect(page.getByRole('heading', { level: 1, name: app.heading })).toBeVisible()
    await expect(connected(page)).toBeVisible()
    await expect(page.locator('html')).toHaveAttribute('lang', 'th')
    await expectAccessible(page)
    expect(problems).toEqual([])
    // The browser must never learn the API's own address.
    expect([...hosts]).toEqual([new URL(app.url).host])
  })

  test(`${app.name} explains a missing page`, async ({ page }) => {
    await page.goto(`${app.url}/missing/page`)

    await expect(page.getByRole('heading', { name: 'ไม่พบหน้านี้' })).toBeVisible()
    await expectAccessible(page)
  })
}

for (const app of portals) {
  test(`${app.name} recovers from an API failure by keyboard`, async ({ page }) => {
    await page.route('**/api/**', (route) => route.abort())
    await page.goto(app.url)
    await expect(page.getByRole('alert')).toBeVisible()
    await expectAccessible(page)

    await page.unroute('**/api/**')
    await page.getByRole('button', { name: 'ลองอีกครั้ง' }).press('Enter')

    await expect(connected(page)).toBeVisible()
  })
}

test.describe('without JavaScript', () => {
  test.use({ javaScriptEnabled: false })

  test('storefront shows its content and can check the API again', async ({ page }) => {
    await page.goto(storefront.url)
    await expect(page.getByRole('heading', { level: 1, name: storefront.heading })).toBeVisible()
    await expect(connected(page)).toBeVisible()

    await page.getByRole('main').getByRole('button').click()

    await expect(connected(page)).toBeVisible()
  })
})
