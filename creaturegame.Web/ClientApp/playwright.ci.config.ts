import { defineConfig } from '@playwright/test';
import base from './playwright.config';

// The CI smoke set: fast specs only; it starts its own stack (e2e/README.md → CI smoke set).
export default defineConfig({
  ...base,
  testMatch: /(^|[\\/])(smoke|starter-select|cadence|battle-ui-cues|battle)\.spec\.ts$/,
  grepInvert: [/move menu: 2×2 grid/, /a won battle is an intermission/],
  retries: 1,
  webServer: [
    {
      command: 'dotnet run --project .. --no-launch-profile',
      url: 'http://localhost:5100/api/Species',
      reuseExistingServer: !process.env.CI,
      timeout: 180_000,
      env: {
        ASPNETCORE_ENVIRONMENT: 'Development',
        ASPNETCORE_URLS: 'http://localhost:5100',
        DevMode__Enabled: 'true',
      },
    },
    {
      command: 'npm run dev',
      url: 'http://localhost:5173',
      reuseExistingServer: !process.env.CI,
      timeout: 120_000,
    },
  ],
});
