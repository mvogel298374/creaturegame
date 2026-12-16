import { describe, it, expect } from 'vitest';
import { createElement } from 'react';
import { renderToStaticMarkup } from 'react-dom/server';
import { presentationFor, type LevelUpRow } from '../generations/presentation';
import type { LevelUpPanel } from '../hooks/useBattleHub';
import { LevelUpPanels } from './LevelUpPanels';

const NAMES = ['SPARKY', 'BUBBLES', 'ROCKY', 'ZIPPY', 'MOSSY', 'EMBER'];
const gen1Rows = presentationFor('One').levelUpRows;

const levelled = (count: number): LevelUpPanel[] =>
  NAMES.slice(0, count).map((creatureName, i) => {
    const n = (i + 1) * 10;
    return {
      creatureName,
      level: 30 + i,
      gains: { maxHp: n + 1, attack: n + 2, defense: n + 3, special: n + 4, speed: n + 5 },
      totals: { maxHp: n + 101, attack: n + 102, defense: n + 103, special: n + 104, speed: n + 105 },
    };
  });

const render = (panels: LevelUpPanel[], rows: readonly LevelUpRow[] = gen1Rows) =>
  renderToStaticMarkup(createElement(LevelUpPanels, { panels, rows }));

const boxes = (html: string) => html.split('class="levelup-panel"').slice(1);
const cells = (html: string, tag: 'td' | 'th') =>
  [...html.matchAll(new RegExp(`<${tag}(?: [^>]*)?>(.*?)</${tag}>`, 'g'))].map(([, cell]) => cell);

describe('LevelUpPanels', () => {
  it('renders nothing when no creature levelled', () => {
    expect(render([])).toBe('');
  });

  it.each([1, 2, 3])('gives each of %i creatures its own box with its own stats', count => {
    const html = boxes(render(levelled(count)));
    expect(html).toHaveLength(count);
    html.forEach((box, i) => {
      const n = (i + 1) * 10;
      expect(box).toContain(NAMES[i]);
      expect(box).toContain(`Lv ${30 + i}`);
      expect(cells(box, 'td')).toEqual([
        'ATTACK', `+${n + 2}`, `${n + 102}`,
        'DEFENSE', `+${n + 3}`, `${n + 103}`,
        'SPEED', `+${n + 5}`, `${n + 105}`,
        'SPECIAL', `+${n + 4}`, `${n + 104}`,
      ]);
    });
  });

  it.each([4, 5, 6])('puts %i creatures in one shared box, a line each with its own stats', count => {
    const html = boxes(render(levelled(count)));
    expect(html).toHaveLength(1);
    expect(html[0]).toContain('LEVEL UP!');
    expect(cells(html[0], 'th').filter(Boolean)).toEqual(['ATTACK', 'DEFENSE', 'SPEED', 'SPECIAL']);
    expect(cells(html[0], 'td')).toEqual(levelled(count).flatMap((_, i) => {
      const n = (i + 1) * 10;
      return [
        NAMES[i], `Lv${30 + i}`,
        `+${n + 2}`, `${n + 102}`, `+${n + 3}`, `${n + 103}`, `+${n + 5}`, `${n + 105}`, `+${n + 4}`, `${n + 104}`,
      ];
    }));
  });

  it("takes the shared box's columns from the generation's row list", () => {
    const [box] = boxes(render(levelled(4), [{ stat: 'speed', label: 'SPD' }, { stat: 'maxHp', label: 'HP' }]));
    expect(cells(box, 'th').filter(Boolean)).toEqual(['SPD', 'HP']);
    expect(cells(box, 'td').slice(0, 6)).toEqual(['SPARKY', 'Lv30', '+15', '115', '+11', '111']);
  });
});
