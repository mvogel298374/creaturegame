import { test, expect } from '@playwright/test';
import { startBattle, fightButton, chooseMove } from './helpers';

interface ArrowWindow {
  __arrows: unknown[];
  __cgBridge: { on: (name: 'playStatArrow', handler: (arrow: unknown) => void) => void };
}

// End-to-end proof for a self-targeting stat move. Bulbasaur @ L50 learns Growth (batch 8), which in
// Gen 1 raises the user's (combined) Special — NOT Attack as modern data reports. This drives the
// move-data fix and the StatStageChanged → "rose" render all the way to the battle log in a browser.
test.describe('Stat-stage moves', () => {
  test("Growth raises Bulbasaur's Special, with an up arrow, and logs it", async ({ page }) => {
    test.setTimeout(60_000);
    // Fixed seed → a reproducible enemy/run, so this can't flake on a shared in-suite backend. On seed 1 Growth
    // lands turn 1 and Bulbasaur (bulky at L50) survives; the retry below is a belt-and-suspenders guard.
    await startBattle(page, 'BULBASAUR', 50, 1);
    await page.evaluate(() => {
      const w = window as unknown as ArrowWindow;
      w.__arrows = [];
      w.__cgBridge.on('playStatArrow', arrow => w.__arrows.push(arrow));
    });

    // Growth can whiff on the Gen 1 1/256 accuracy bug; retry across a few turns until it lands
    // (Bulbasaur is bulky enough at L50 to survive the attempts). It almost always lands turn 1.
    const roseLine = page.locator('.log-line').filter({ hasText: /BULBASAUR's Special rose!/ }).first();

    let rose = false;
    for (let i = 0; i < 5 && !rose; i++) {
      if (!(await fightButton(page).isEnabled().catch(() => false))) break;
      await chooseMove(page, 'GROWTH').catch(() => {});
      rose = await roseLine.waitFor({ state: 'visible', timeout: 8_000 })
        .then(() => true).catch(() => false);
    }

    expect(rose, "expected a \"BULBASAUR's Special rose!\" log line").toBe(true);
    expect(await page.evaluate(() => (window as unknown as ArrowWindow).__arrows))
      .toContainEqual({ side: 'player', direction: 'up', count: 1 });
  });
});
