import AxeBuilder from '@axe-core/playwright'
import { expect, test, type ConsoleMessage, type Page } from '@playwright/test'

const missing = 'ไม่พบหน้านี้'
const signIn = 'เข้าสู่ระบบ'

// `connected` finds something that an app shows only after the API has answered.
const storefront = {
  name: 'storefront',
  url: 'http://localhost:3000/products',
  heading: 'สินค้าทั้งหมด',
  missing,
  // The number of products, which is 0 in an empty database.
  connected: (page: Page) => page.getByRole('heading', { level: 2, name: /^[\d,]+ รายการ$/ }),
}
// Nobody is signed in to a portal here, so every page is the sign-in form. It appears once the API says there is no
// session.
const portal = (name: string, url: string, area: string) => ({
  name,
  url,
  heading: signIn,
  missing: signIn,
  connected: (page: Page) => page.getByRole('button', { name: signIn }),
  session: `${url}/api/v1/${area}/auth/session`,
})
const roasterPortal = portal('roaster-portal', 'http://localhost:3001', 'brand')
const systemAdmin = portal('system-admin', 'http://localhost:3002', 'admin')
const apps = [storefront, roasterPortal, systemAdmin]
const portals = [roasterPortal, systemAdmin]

/** The browser reports the API's normal answer to a visitor without a session as an error. */
const isSignedOutAnswer = (message: ConsoleMessage) =>
  portals.some(({ session }) => message.location().url === session) &&
  message.text().includes('401')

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
      if (message.type() === 'error' && !isSignedOutAnswer(message)) problems.push(message.text())
    })
    page.on('request', (request) => hosts.add(new URL(request.url()).host))

    await page.goto(app.url)

    await expect(page.getByRole('heading', { level: 1, name: app.heading })).toBeVisible()
    await expect(app.connected(page)).toBeVisible()
    await expect(page.locator('html')).toHaveAttribute('lang', 'th')
    await expectAccessible(page)
    expect(problems).toEqual([])
    // The browser must never learn the API's own address.
    expect([...hosts]).toEqual([new URL(app.url).host])
  })

  test(`${app.name} answers an unknown address`, async ({ page }) => {
    await page.goto(new URL('/missing/page', app.url).href)

    await expect(page.getByRole('heading', { name: app.missing })).toBeVisible()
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

    await expect(app.connected(page)).toBeVisible()
  })
}

test('storefront has an accessible sign-in page', async ({ page }) => {
  await page.goto(new URL('/sign-in', storefront.url).href)

  await expect(page.getByRole('heading', { level: 1, name: signIn })).toBeVisible()
  await expectAccessible(page)
})

test.describe('without JavaScript', () => {
  test.use({ javaScriptEnabled: false })

  test('storefront leads a guest from the account to signing in', async ({ page }) => {
    await page.goto(new URL('/account', storefront.url).href)

    await expect(page.getByRole('heading', { level: 1, name: signIn })).toBeVisible()
    await expect(page.locator('input[name="return"]').first()).toHaveValue('/account')
  })

  test('storefront leads from a taste to its products', async ({ page }) => {
    await page.goto(new URL('/', storefront.url).href)
    const tastes = page.getByRole('group', { name: 'เลือกรส' })
    await tastes.getByRole('radio', { name: 'หอมหวาน' }).check()
    await page.getByRole('link', { name: /^ดูทั้งหมด.*รสหอมหวาน$/ }).click()

    await expect(page).toHaveURL(`${storefront.url}?taste=sweet`)
    await expect(storefront.connected(page)).toBeVisible()
  })

  test('storefront opens the sign-in page', async ({ page }) => {
    await page.goto(new URL('/', storefront.url).href)
    await page.getByRole('link', { name: signIn }).click()

    await expect(page.getByRole('heading', { level: 1, name: signIn })).toBeVisible()
    await expect(page.getByRole('button', { name: 'Google' })).toBeVisible()
    // Codes by email are off unless somebody turns them on.
    await expect(page.getByRole('textbox')).toHaveCount(0)
  })
})
