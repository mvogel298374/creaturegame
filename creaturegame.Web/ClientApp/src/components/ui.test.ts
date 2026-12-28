/// <reference types="vite/client" />
import { describe, it, expect } from 'vitest';
import uiCss from './ui.css?raw';
import indexCss from '../index.css?raw';
import { contrast } from '../utils/contrast';

const sheets = import.meta.glob<string>('../**/*.css', { query: '?raw', import: 'default', eager: true });
const TERRAIN = ['BattleScreen.css .town-map-cell'];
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

  it.each([
    ['starter select', 'StarterSelection.css', 'select-error'],
    ['Story', 'NewGame.css', 'story-error'],
  ])('keeps %s error text at 4.5:1 or better on the page background', (_, file, rule) => {
    const color = sheets[`../pages/${file}`].match(new RegExp(`gen1"\\] \\.${rule} \\{[^}]*color: (#[0-9a-f]{6})`))?.[1] ?? '';
    expect(contrast(color, token('--ks-fog'))).toBeGreaterThanOrEqual(4.5);
  });

  it('swaps ink and paper on a hovered button', () => {
    expect(uiCss).toMatch(/:is\(:hover, :focus-visible\):not\(:disabled\) \{\s*color: var\(--ui-paper\);\s*background: var\(--ui-ink\);/);
  });

  it('draws the dot texture on the map terrain only', () => {
    const dotted = Object.entries(sheets).flatMap(([file, css]) =>
      dottedRules(css).map(selector => `${file.split('/').pop()} ${selector.replace('[data-generation="gen1"] ', '')}`));
    expect(dotted).toEqual(TERRAIN);
  });
});
