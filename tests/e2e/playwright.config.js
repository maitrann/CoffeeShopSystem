// @ts-check
const { defineConfig } = require('@playwright/test')

// The site must already be running (see README "Run locally").
// CAFENA_URL = MVC site, CAFENA_API_URL = Web API. Defaults match the local IIS Express ports.
module.exports = defineConfig({
  testDir: '.',
  timeout: 120_000,
  workers: 1, // tests share one QA account and its cart
  globalSetup: require.resolve('./global-setup.js'),
  reporter: [['list']],
  use: {
    baseURL: process.env.CAFENA_URL || 'http://localhost:49844',
    channel: process.env.PW_CHANNEL || 'msedge',
    viewport: { width: 1366, height: 900 },
    navigationTimeout: 120_000,
    actionTimeout: 15_000,
  },
})
