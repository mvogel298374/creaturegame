import { test, expect, type Page } from '@playwright/test';
import { answerNicknameIfPresent, playToRunEnd } from './helpers';

const balls = (page: Page) => page.locator('.story-ball');
const opened = (page: Page) => page.locator('.story-ball[aria-pressed="true"]');
const line = (page: Page) => page.locator('.story-text');

const expectPicture = async (page: Page, name: string) => {
  const picture = page.locator('.story-portrait');
  await expect(picture).toHaveAttribute('alt', name);
  await expect(picture).toBeVisible();
  await expect.poll(() => picture.evaluate((img: HTMLImageElement) => img.naturalWidth)).toBeGreaterThan(0);
};

// Playwright marks every `down` after the first as a repeat.
const holdEnter = async (page: Page) => {
  for (let i = 0; i < 4; i++) {
    await page.keyboard.down('Enter');
    await page.waitForTimeout(50);
  }
  await page.keyboard.up('Enter');
};

test.describe('Story start', () => {
  test("Oak's intro leads to the balls, NO returns to them, and YES starts a level 5 run", async ({ page }) => {
    const starts: Record<string, unknown>[] = [];
    page.on('request', r => { if (r.url().endsWith('/api/game/start')) starts.push(r.postDataJSON()); });

    await page.goto('/?e2e=1');
    await page.locator('.btn-new-game').focus();
    await holdEnter(page);
    const modes = page.locator('.mode-btn');
    await expect(modes).toContainText(['STORY', 'SANDBOX']);
    await expect(modes.first()).toBeFocused();
    await page.keyboard.press('Enter');

    await expect(line(page)).toContainText('Hello there!');
    await page.keyboard.press('Enter');
    await expect(line(page)).toContainText('My name is OAK!');
    await expectPicture(page, 'OAK');
    await line(page).click();
    await expect(line(page)).toContainText('This world is inhabited');
    await expectPicture(page, 'NIDORINO');
    await page.keyboard.press('Escape');
    await expect(line(page)).toContainText('For some people');
    await expect(balls(page)).toHaveCount(0);
    await page.getByRole('button', { name: /SKIP/ }).click();

    await expect(line(page)).toHaveText('First, what is your name?');
    await expectPicture(page, 'You');
    await expect(page.getByLabel('Your name')).toBeFocused();
    await page.keyboard.type('Ash');
    await page.keyboard.press('Enter');
    await expect(balls(page)).toHaveCount(3);
    await page.keyboard.press('Enter');
    await expect(balls(page)).toHaveCount(3);
    await page.keyboard.press('Tab');
    await expect(balls(page).first()).toBeFocused();
    await page.keyboard.press('ArrowRight');
    await expect(balls(page).nth(1)).toBeFocused();
    await expect(opened(page)).toHaveCount(0);
    await balls(page).nth(2).click();
    await expect(line(page)).toHaveText('So! You want the plant POKéMON, BULBASAUR?');
    await expect(page.getByRole('img', { name: 'BULBASAUR' })).toBeVisible();
    await expect(balls(page)).toHaveCount(3);
    await expect(opened(page)).toHaveCount(1);
    await line(page).click();
    await page.keyboard.press('Escape');
    await expect(opened(page)).toHaveCount(0);
    await balls(page).nth(2).click();
    await balls(page).nth(1).click();
    await expect(line(page)).toHaveText('So! You want the water POKéMON, SQUIRTLE?');
    await expect(opened(page)).toHaveCount(1);
    await expect(page.getByRole('img', { name: 'BULBASAUR' })).toHaveCount(0);
    await page.getByRole('button', { name: 'NO', exact: true }).click();
    await expect(opened(page)).toHaveCount(0);

    await balls(page).first().click();
    await expect(line(page)).toHaveText('So! You want the fire POKéMON, CHARMANDER?');
    await page.getByRole('button', { name: 'YES', exact: true }).click();
    await page.keyboard.press('Enter');
    await expect(line(page)).toHaveText('Ash received a CHARMANDER!');
    await holdEnter(page);
    await expect(page.locator('.nickname-modal')).toBeVisible();
    expect(starts).toHaveLength(0);
    await answerNicknameIfPresent(page);

    await expect(page).toHaveURL(/\/battle$/);
    await expect(page.locator('.town-map-town--offered').first()).toBeVisible({ timeout: 15_000 });
    await page.locator('.town-map-town--offered').first().click();
    await page.getByRole('button', { name: 'BADGES' }).click({ timeout: 15_000 });
    const faces = page.locator('.badge-slot:not(.badge-slot--won) .badge-icon img');
    await expect(faces).toHaveCount(8);
    await expect.poll(() => faces.first().evaluate((img: HTMLImageElement) => img.naturalWidth)).toBeGreaterThan(0);
    expect(starts).toHaveLength(1);
    expect(starts[0]).toMatchObject({ mode: 'Story', speciesId: 4, level: 5, difficulty: 'Normal', playerName: 'Ash' });
  });

  test('a Story run starts without the pictures, and PLAY AGAIN returns to the mode choice', async ({ page }) => {
    test.setTimeout(180_000);
    await page.route('**/sprites/story/**', route => route.abort());
    await page.goto('/story?e2e=1&seed=1');
    for (let i = 0; i < 6; i++) await page.getByRole('button', { name: 'Next' }).click();
    await expect(line(page)).toHaveText('First, what is your name?');
    await page.keyboard.press('Enter');
    await expect(line(page)).toHaveText('Right! So your name is RED!');
    await page.getByRole('button', { name: /SKIP/ }).click();
    await balls(page).first().click();
    await page.getByRole('button', { name: 'YES', exact: true }).click();
    await page.getByRole('button', { name: 'Next' }).click();
    await page.getByRole('button', { name: 'Next' }).click();
    await expect(page.locator('.nickname-modal')).toBeVisible();
    await answerNicknameIfPresent(page);
    await page.locator('.town-map-town--offered').first().click({ timeout: 15_000 });

    await page.getByRole('button', { name: 'BADGES' }).click({ timeout: 15_000 });
    const badgeCase = page.getByRole('dialog', { name: 'Badges' });
    await expect(badgeCase.locator('.badge-slot')).toHaveCount(8);
    await expect(badgeCase.locator('.badge-slot--won')).toHaveCount(0);
    await expect(badgeCase).toContainText('Brock');
    await expect(badgeCase.locator('.badge-icon')).toHaveCount(0);
    await page.keyboard.press('Escape');
    await expect(badgeCase).toHaveCount(0);

    await playToRunEnd(page);
    await page.getByRole('button', { name: /PLAY AGAIN/i }).click();
    await expect(page).toHaveURL(/\/new$/);
    await expect(page.locator('.mode-btn')).toContainText(['STORY', 'SANDBOX']);
  });
});
