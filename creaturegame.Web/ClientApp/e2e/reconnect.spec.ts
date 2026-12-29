import { test, expect, type Page } from '@playwright/test';
import {
  startBattle, attackUntilShowing, answerRunPromptIfPresent, fightButton, playCurrentRunUntil, logLines, chooseMove,
  answerNicknameIfPresent,
} from './helpers';

// R1d-a (docs/RECONNECT_RESILIENCE.md); a win's drop is a roll, so walk seeds as reward-drop.spec does.
const SEEDS = [1, 2, 3, 4, 5, 6];

async function reachTheNextTurn(page: Page) {
  await expect(async () => {
    await answerRunPromptIfPresent(page, { drafts: 'decline' });
    expect(await fightButton(page).isEnabled().catch(() => false)).toBe(true);
  }).toPass({ timeout: 30_000 });
}

// The pinned map covers the controls, so it is opened only to be read and closed by its own button.
async function readMap(page: Page) {
  const ladder = page.locator('.ladder-node');
  await expect(ladder).toHaveCount(0, { timeout: 10_000 }); // outlasts an auto-peek
  await page.getByRole('button', { name: 'Toggle route map' }).click();
  await expect(ladder.first()).toBeVisible();
  const pin = await ladder.evaluateAll(nodes => nodes.findIndex(n => n.classList.contains('ladder-node--current')));
  const [land, place] = await page.locator('.map-brand .encounter-map-biome').allTextContents();
  const towns = await page.locator('.town-map-town').evaluateAll(nodes => nodes.map(n => ({
    label: n.getAttribute('aria-label'),
    at: [(n as HTMLElement).style.left, (n as HTMLElement).style.top],
    visited: n.querySelector('.town-map-marker--open') !== null,
  })));
  await page.getByRole('button', { name: 'Close map' }).click();
  await expect(ladder).toHaveCount(0, { timeout: 10_000 });
  return { pin, land, place, towns };
}

const readLadderPin = async (page: Page) => (await readMap(page)).pin;

async function startStory(page: Page, seed: number) {
  await page.goto(`/story?e2e=1&seed=${seed}`);
  await page.getByRole('button', { name: /SKIP/ }).click();
  await expect(page.getByLabel('Your name')).toBeFocused();
  await page.keyboard.press('Enter');
  await page.locator('.story-ball').first().click();
  await page.getByRole('button', { name: 'YES', exact: true }).click();
  await page.getByRole('button', { name: 'Next' }).click();
  await page.getByRole('button', { name: 'Next' }).click();
  await expect(page.locator('.nickname-modal')).toBeVisible();
  await answerNicknameIfPresent(page);
  await page.locator('.town-map-town--offered').first().click({ timeout: 15_000 });
}

const battlesStarted = async (page: Page) => (await logLines(page)).filter(l => / VS /.test(l)).length;

const takenOverPanel = (page: Page) => page.getByText('This run is now open in another window');

// useBattleHub's E2E seam (R1d-f): a server-side abort, finished reconnects, and every event type received.
type HubSeam = { __cgHub?: { reconnects: number; events: string[]; drop: () => void } };

const readSeam = (page: Page) =>
  page.evaluate(() => {
    const seam = (window as unknown as HubSeam).__cgHub!;
    return { reconnects: seam.reconnects, events: [...seam.events] };
  });

// Drops the connection server-side and waits for the reconnect replay through its last event; returns the replay.
async function blip(page: Page, lastReplayed: string): Promise<string[]> {
  const before = await readSeam(page);
  await page.evaluate(() => (window as unknown as HubSeam).__cgHub!.drop());
  let replayed: string[] = [];
  await expect(async () => {
    const now = await readSeam(page);
    expect(now.reconnects).toBeGreaterThan(before.reconnects);
    replayed = now.events.slice(before.events.length);
    expect(replayed).toContain(lastReplayed);
  }).toPass({ timeout: 15_000 });
  return replayed;
}

test.describe('Reconnect restores the route map (R1d-d)', () => {
  test('a refresh mid-biome keeps the ladder pin on the node in progress', async ({ page }) => {
    test.setTimeout(150_000);
    await startBattle(page, 'CHARIZARD', 50, 1);
    const reached = await playCurrentRunUntil(
      page,
      async p => (await battlesStarted(p)) >= 2 && (await fightButton(p).isEnabled().catch(() => false)),
      { drafts: 'decline' },
    );
    expect(reached, 'the run never reached a second battle').toBe(true);
    const before = await readLadderPin(page);
    expect(before).toBeGreaterThanOrEqual(1);

    await page.reload();
    await expect(fightButton(page)).toBeEnabled({ timeout: 20_000 });
    await expect(takenOverPanel(page)).toHaveCount(0);
    expect(await readLadderPin(page)).toBe(before);
  });

  test('a refresh mid-place in Story brings back the map, the place name and the pin', async ({ page }) => {
    test.setTimeout(150_000);
    let reached = false;
    for (const seed of SEEDS) {
      await startStory(page, seed);
      reached = await playCurrentRunUntil(
        page,
        async p => (await battlesStarted(p)) >= 2 && (await fightButton(p).isEnabled().catch(() => false)),
        { drafts: 'decline' },
      );
      if (reached) break;
    }
    expect(reached, 'no seeded Story run reached a second battle').toBe(true);
    const before = await readMap(page);
    expect(before.pin).toBeGreaterThanOrEqual(1);
    expect(before.land).toBe('Pallet Town to Pewter City');
    expect(before.towns.map(t => t.label)).toContain(`${before.place} (current)`);

    await page.reload();
    await expect(fightButton(page)).toBeEnabled({ timeout: 20_000 });
    await expect(takenOverPanel(page)).toHaveCount(0);
    expect(await readMap(page)).toEqual(before);
  });
});

test.describe('Reconnect replays an open prompt (R1d-a)', () => {
  test('a refresh with the reward choice open brings it back; once picked, a refresh does not', async ({ page }) => {
    test.setTimeout(150_000);
    const modal = page.locator('.reward-modal');
    let open = false;
    for (const seed of SEEDS) {
      await startBattle(page, 'CHARIZARD', 50, seed);
      if ((open = await attackUntilShowing(page, modal))) break;
    }
    expect(open, 'no seeded first battle popped the reward modal').toBe(true);

    await page.reload();
    await expect(modal).toBeVisible({ timeout: 15_000 });
    await modal.locator('.reward-card--gold').click();
    await expect(modal).toHaveCount(0);
    await reachTheNextTurn(page);

    // .modal-overlay covers every run prompt, not just the reward.
    await page.reload();
    await expect(fightButton(page)).toBeEnabled({ timeout: 20_000 });
    await expect(page.locator('.modal-overlay')).toHaveCount(0);
    await expect(takenOverPanel(page)).toHaveCount(0);
  });
});

test.describe('A second window takes the run over (R1d-c)', () => {
  test('the first window is told and blocked; the second plays on with the saved game intact', async ({ page, context }) => {
    test.setTimeout(90_000);
    await startBattle(page, 'CHARIZARD', 50, 1);
    await expect(fightButton(page)).toBeEnabled({ timeout: 20_000 });
    const savedGame = () => page.evaluate(() => localStorage.getItem('creaturegame.activeGame'));
    await expect.poll(async () => JSON.parse((await savedGame()) ?? '{}').lead).toEqual({ name: 'CHARIZARD', level: 50 });
    const saved = await savedGame();

    const second = await context.newPage();
    await second.goto(page.url());
    await expect(fightButton(second)).toBeEnabled({ timeout: 20_000 });

    await expect(takenOverPanel(page)).toBeVisible({ timeout: 10_000 });
    await expect(fightButton(page)).toHaveCount(0);
    await expect(takenOverPanel(second)).toHaveCount(0);
    expect(await second.evaluate(() => localStorage.getItem('creaturegame.activeGame'))).toBe(saved);

    await chooseMove(second);
    await expect.poll(async () => (await logLines(second)).some(l => / used /.test(l)), { timeout: 15_000 }).toBe(true);
  });
});

test.describe('A blip changes nothing on screen (R1d-f)', () => {
  test('a blip mid-battle re-announces nothing, keeps the pin, and the move menu stays live', async ({ page }) => {
    test.setTimeout(150_000);
    await startBattle(page, 'CHARIZARD', 50, 1);
    const reached = await playCurrentRunUntil(
      page,
      async p => (await battlesStarted(p)) >= 2 && (await fightButton(p).isEnabled().catch(() => false)),
      { drafts: 'decline' },
    );
    expect(reached, 'the run never reached a second battle').toBe(true);
    const pin = await readLadderPin(page);
    const logBefore = (await logLines(page)).length;

    const replayed = await blip(page, 'TurnStarted');
    expect(replayed, 'the server replayed the battle').toContain('BattleStarted');

    await chooseMove(page);
    await expect.poll(async () => (await logLines(page)).slice(logBefore).some(l => / used /.test(l)), {
      timeout: 15_000,
    }).toBe(true);
    await expect(fightButton(page)).toBeEnabled({ timeout: 15_000 });
    await expect(takenOverPanel(page)).toHaveCount(0);
    // Replayed steps queue ahead of the turn's, so anything a replay re-announced lands before the first move line.
    const sinceBlip = (await logLines(page)).slice(logBefore);
    const beforeTheMove = sinceBlip.slice(0, sinceBlip.findIndex(l => / used /.test(l)));
    expect(beforeTheMove.filter(l => / VS |^Entered /.test(l))).toEqual([]);
    // A faint would move the pin legitimately; fail loudly rather than skip the pin check.
    expect(sinceBlip.filter(l => /fainted!/.test(l)), 'the checked turn must not end the battle').toEqual([]);
    expect(await readLadderPin(page)).toBe(pin);
  });

  test('a blip with the reward choice open keeps it up and answerable', async ({ page }) => {
    test.setTimeout(150_000);
    const modal = page.locator('.reward-modal');
    let open = false;
    for (const seed of SEEDS) {
      await startBattle(page, 'CHARIZARD', 50, seed);
      if ((open = await attackUntilShowing(page, modal))) break;
    }
    expect(open, 'no seeded first battle popped the reward modal').toBe(true);

    const replayed = await blip(page, 'RewardChoiceOffered');

    expect(replayed, 'a finished battle is never replayed').not.toContain('BattleStarted');
    await expect(modal).toBeVisible();
    await expect(takenOverPanel(page)).toHaveCount(0);
    await modal.locator('.reward-card--gold').click();
    await expect(modal).toHaveCount(0);
    await reachTheNextTurn(page);
  });
});
