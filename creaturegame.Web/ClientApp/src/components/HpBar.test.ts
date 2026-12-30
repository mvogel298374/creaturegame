import { describe, it, expect } from 'vitest';
import { createElement } from 'react';
import { renderToStaticMarkup } from 'react-dom/server';
import { HpBar } from './HpBar';

const render = (hp: number, maxHp: number, showNumbers: boolean) =>
  renderToStaticMarkup(createElement(HpBar, { id: 1, hp, maxHp, showNumbers }));
const text = (html: string) => html.replace(/<[^>]*>/g, '');

describe('the HP bar', () => {
  it('shows the numbers when asked, down to 0', () => {
    expect(text(render(83, 120, true))).toBe('HP83/120');
    expect(text(render(0, 120, true))).toBe('HP0/120');
  });

  it('shows only the bar otherwise', () => {
    const html = render(30, 120, false);
    expect(text(html)).toBe('HP');
    expect(html).toContain('width:25%');
  });

  it.each([true, false])('is full and without numbers before the first turn (numbers asked for: %j)', showNumbers => {
    const html = render(0, 1, showNumbers);
    expect(text(html)).toBe('HP');
    expect(html).toContain('width:100%');
  });
});
