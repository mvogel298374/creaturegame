import { test, expect } from '@playwright/test';
import { startBattle } from './helpers';

// The CHECK POKEMON creature status screen (STATS and MOVES pages), fed by GET /api/game/{gameId}/player/{slot}.
// Structure-level assertions only — the DV/stat/Stat-Exp values are RNG per run, so we assert shape (five
// stat rows each carrying a DV + Stat-Exp readout, move entries, the sprite), not exact numbers.
test.describe('Creature overview (CHECK POKEMON)', () => {
  test('fills the window with STATS (5 stats, DV + Stat-Exp, OT), then MOVES, and BACK or Escape closes it', async ({ page }) => {
    test.setTimeout(60_000);
    await startBattle(page, 'CHARIZARD', undefined, undefined, { playerName: 'Ash' });

    await page.getByRole('button', { name: /CHECK POKEMON/i }).click();

    // STATS is the first page: the five Gen 1 stats, each with its DV and EV (Stat-Exp).
    const rows = page.locator('.overview-stat-row');
    await expect(rows).toHaveCount(5);
    await expect(rows.first().locator('.overview-chip--dv')).toBeVisible();
    await expect(rows.first().locator('.overview-chip--ev')).toBeVisible();

    await expect(page.locator('.overview-sprite')).toBeVisible();
    await expect(page.locator('.overview-panel .ui-field', { hasText: 'OT/' })).toContainText('Ash');
    const box = await page.locator('.overview-panel').boundingBox();
    expect(box).toMatchObject({ x: 0, y: 0, ...page.viewportSize() });

    // MOVES page — at least one move.
    await page.locator('.overview-tab', { hasText: 'MOVES' }).click();
    await expect(page.locator('.overview-move').first()).toBeVisible();

    await page.getByRole('button', { name: /BACK/i }).click();
    await expect(page.locator('.overview-panel')).toBeHidden();

    await page.getByRole('button', { name: /CHECK POKEMON/i }).click();
    await page.keyboard.press('Escape');
    await expect(page.locator('.overview-panel')).toBeHidden();
  });
});
