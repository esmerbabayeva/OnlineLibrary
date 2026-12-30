import { defineConfig } from '@playwright/test'
import { API_URL, SITE_URL } from './e2e/settings.ts'

const isCi = !!process.env.CI

/** The tests start their own API with an empty database, so the development database is never touched. */
export default defineConfig({
  testDir: 'e2e',
  globalTeardown: './e2e/teardown.ts',
  forbidOnly: isCi,
  retries: isCi ? 1 : 0,
  workers: isCi ? 2 : 3,
  reporter: isCi ? [['github'], ['html', { open: 'never' }]] : 'list',
  use: {
    baseURL: SITE_URL,
    channel: 'chrome',
    locale: 'az-AZ',
    trace: 'retain-on-failure',
  },
  webServer: [
    { command: 'node e2e/start-api.ts', url: `${API_URL}/api/v1/categories`, timeout: 240_000, stdout: 'pipe' },
    {
      command: `npx vite build --outDir e2e/.data/site --emptyOutDir --logLevel warn && npx vite preview --outDir e2e/.data/site --port ${new URL(SITE_URL).port} --strictPort`,
      url: SITE_URL,
      env: { LIBER_API: API_URL },
      timeout: 120_000,
    },
  ],
})
