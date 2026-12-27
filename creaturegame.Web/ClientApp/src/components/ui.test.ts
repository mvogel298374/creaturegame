/// <reference types="vite/client" />
import { describe, it, expect } from 'vitest';
import uiCss from './ui.css?raw';
import indexCss from '../index.css?raw';
import { contrast } from '../utils/contrast';

const sheets = import.meta.glob<string>('../**/*.css', { query: '?raw', import: 'default', eager: true });
const TERRAIN = ['BattleScreen.css .town-map-cell'];
// Step 5 of docs/TODO.md §4.3 "tidy look" empties this list.
const WAITING = [
  'BattleScreen.css .encounter-map',
  'BattleScreen.css .encounter-map--pinned::before',
  'BattleScreen.css .ladder-node .ladder-icon',
];
const token = (name: string) => indexCss.match(new RegExp(`${name}:\\s*(#[0-9a-fA-F]{3,6})`))?.[1] ?? '';

const dottedRules = (css: string) =>
  [...css.replace(/\/\*[\s\S]*?\*\//g, '').matchAll(/([^{}]+)\{([^{}]*)\}/g)]
    .filter(([, , body]) => /background[^;]*var\(--ks-grain\)/.test(body))
    .map(([, selector]) => selector.trim());

describe('Gen 1 shared panel style', () => {
  it.each([
    ['text on paper', '--ks-ink', '--ks-fill'],
    ['small print on paper', '--ks-dim', '--ks-fill'],
    ['text on the page background', '--ks-ink', '--ks-fog'],
  ])('keeps %s at 4.5:1 or better', (_, text, ground) => {
    expect(contrast(token(text), token(ground))).toBeGreaterThanOrEqual(4.5);
  });

  it('keeps starter select error text at 4.5:1 or better on the page background', () => {
    const color = sheets['../pages/StarterSelection.css'].match(/gen1"\] \.select-error \{[^}]*color: (#[0-9a-f]{6})/)?.[1] ?? '';
    expect(contrast(color, token('--ks-fog'))).toBeGreaterThanOrEqual(4.5);
  });

  it('swaps ink and paper on a hovered button', () => {
    expect(uiCss).toMatch(/:is\(:hover, :focus-visible\):not\(:disabled\) \{\s*color: var\(--ui-paper\);\s*background: var\(--ui-ink\);/);
  });

  it('draws no dot texture outside the surfaces still waiting for their step', () => {
    const dotted = Object.entries(sheets).flatMap(([file, css]) =>
      dottedRules(css).map(selector => `${file.split('/').pop()} ${selector.replace('[data-generation="gen1"] ', '')}`));
    expect(dotted.sort()).toEqual([...TERRAIN, ...WAITING].sort());
  });
});
