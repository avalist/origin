import { defineConfig, devices } from '@playwright/test'

// Runs against the apps that AppHost starts.
export default defineConfig({
  testDir: './e2e',
  forbidOnly: true,
  // The development servers compile each page on its first request.
  timeout: 60_000,
  expect: { timeout: 15_000 },
  reporter: 'list',
  use: {
    ...devices['Desktop Chrome'],
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },
})
