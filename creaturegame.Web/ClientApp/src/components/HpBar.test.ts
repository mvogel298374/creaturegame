import { describe, it, expect } from 'vitest';
import { createElement } from 'react';
import { renderToStaticMarkup } from 'react-dom/server';
import { FoeHpBar } from './HpBar';

const render = (hp: number, maxHp: number, devMode: boolean) =>
  renderToStaticMarkup(createElement(FoeHpBar, { hp, maxHp, devMode }));
const text = (html: string) => html.replace(/<[^>]*>/g, '');

describe("the foe's HP bar", () => {
  it('shows the numbers in Dev Mode, down to 0', () => {
    expect(text(render(83, 120, true))).toBe('HP83/120');
    expect(text(render(0, 120, true))).toBe('HP0/120');
  });

  it('shows only the bar outside Dev Mode', () => {
    const html = render(30, 120, false);
    expect(text(html)).toBe('HP');
    expect(html).toContain('width:25%');
  });

  it.each([true, false])('is full and without numbers before the first turn (Dev Mode %j)', devMode => {
    const html = render(0, 1, devMode);
    expect(text(html)).toBe('HP');
    expect(html).toContain('width:100%');
  });
});
