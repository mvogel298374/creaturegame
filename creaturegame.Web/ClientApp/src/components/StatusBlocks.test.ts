import { createElement } from 'react';
import { describe, it, expect } from 'vitest';
import { renderToStaticMarkup } from 'react-dom/server';
import { StatusPageView } from './StatusBlocks';
import { levelUpGoal, rankBar, type BarComparison } from '../battle/statusScreen';
import { presentationFor, type StatusScreen } from '../generations/presentation';
import type { PlayerOverview } from '../types/PlayerOverview';

const row = (label: string, rank: number, speciesRank = 50) => ({ label, value: 87, dv: 11, statExp: 2140, rank, speciesRank });
const SHEET: PlayerOverview = {
  name: 'SPROUT', speciesName: 'VENUSAUR', speciesId: 3, level: 42, type1: 'Grass', type2: 'Poison',
  status: 'Poison', hp: 52, maxHp: 134, xpThisLevel: 1240, xpToNextLevel: 5328, experience: 67745,
  baseStatTotal: 425, stats: [row('HP', 82), row('ATK', 20), row('DEF', 50), row('SPC', 88), row('SPD', 68)],
  moves: [{ name: 'razor-leaf', type: 'Grass', category: 'Special', power: 55, accuracy: 95, ppCurrent: 22, ppMax: 25, description: null }],
  trainer: { name: 'RED', id: 874 }, stages: null,
};

const GEN1 = presentationFor('One').statusScreen;
const draw = (page: number, d = SHEET, screen: StatusScreen = GEN1, enemy = false, versus: BarComparison = 'all') =>
  renderToStaticMarkup(createElement(StatusPageView, { page: screen.pages[page], screen, d, ranges: null, enemy, versus, onVersus: () => {} }));
const inOrder = (html: string, words: string[]) => {
  const at = words.map(w => html.indexOf(w));
  expect(at).not.toContain(-1);
  expect(at).toEqual([...at].sort((a, b) => a - b));
};

describe('the Gen 1 status screen', () => {
  it('has two pages: the creature, then its moves', () => {
    expect(GEN1.pages.map(p => p.label)).toEqual(['STATS', 'MOVES']);
    expect(draw(1)).toContain('RAZOR LEAF');
  });

  it('lists the stats in Gen 1 order, not the order the server sends', () => {
    inOrder(draw(0), ['ATTACK', 'DEFENSE', 'SPEED', 'SPECIAL']);
  });

  it('puts EXP and LEVEL UP under HP, with the total EXP', () => {
    inOrder(draw(0), ['52/134', '67,745', '4,088 to Lv43', 'STATUS/']);
  });

  it('prints the ID No. as five digits, with the OT', () => {
    inOrder(draw(0), ['00874', 'RED']);
  });

  it('always lists four moves, dashing the empty slots as Gen 1 does', () => {
    const slots = (html: string) => [html.split('class="overview-move"').length - 1, html.split('PP --').length - 1];
    expect(slots(draw(1))).toEqual([4, 3]);
    expect(slots(draw(1, { ...SHEET, moves: Array(4).fill(SHEET.moves[0]) }))).toEqual([4, 0]);
  });

  it('leaves EXP, ID No. and OT off a foe, and shows its stages', () => {
    const html = draw(0, { ...SHEET, trainer: null, stages: [{ stat: 'Attack', stage: 2 }] }, GEN1, true);
    expect(html).not.toMatch(/EXP POINTS|LEVEL UP|ID№|OT\//);
    expect(html).toContain('Attack +2');
  });
});

describe('the stat bar switch', () => {
  const strongWithPoorDvs = { ...SHEET, stats: [row('ATK', 90, 10)] };

  it('draws the all-species rank under VS ALL and the own-species rank under VS SAME SPECIES', () => {
    const all = draw(0, strongWithPoorDvs);
    expect(all).toContain('aria-label="above the median species"');
    expect(all).toContain('left:50%;width:40%');
    const own = draw(0, strongWithPoorDvs, GEN1, false, 'species');
    expect(own).toContain('aria-label="below the median of its own species"');
    expect(own).toContain('left:10%;width:40%');
  });

  it('changes nothing but the bars and which button is pressed', () => {
    const rest = (html: string) => html.replace(/<div class="overview-rank".*?<\/div><\/div>/g, '').replace(/aria-pressed="\w+"/g, '');
    expect(rest(draw(0, strongWithPoorDvs, GEN1, false, 'species'))).toBe(rest(draw(0, strongWithPoorDvs)));
  });

  it("is on the foe's sheet too", () => {
    expect(draw(0, { ...SHEET, trainer: null }, GEN1, true)).toContain('VS SAME SPECIES');
  });
});

describe('another generation', () => {
  it('draws its own pages and stat rows from the registry alone', () => {
    const three: StatusScreen = {
      pages: [
        { label: 'STATUS', top: ['picture'], main: ['identity'] },
        { label: 'MOVES', top: ['header'], main: ['moves'] },
        { label: 'STATS', top: ['picture'], main: ['stats'] },
      ],
      statRows: [{ stat: 'SPA', label: 'SPCL.ATK' }, { stat: 'SPD_', label: 'SPCL.DEF' }],
    };
    const split = { ...SHEET, stats: [row('SPA', 60), row('SPD_', 40)] };
    expect(draw(0, split, three)).not.toContain('SPCL.ATK');
    inOrder(draw(2, split, three), ['SPCL.ATK', 'SPCL.DEF']);
    expect(draw(2, split, three)).not.toContain('ATTACK');
  });
});

describe('levelUpGoal', () => {
  it('gives what is left and the next level', () => {
    expect(levelUpGoal(SHEET)).toEqual({ left: 4088, level: 43 });
  });

  it('stays at 0 to Lv100 at the cap, never Lv101', () => {
    expect(levelUpGoal({ level: 100, xpThisLevel: 1, xpToNextLevel: 1 })).toEqual({ left: 0, level: 100 });
  });
});

describe('rankBar', () => {
  it('grows from the middle: right above the median, left below it, nothing on it', () => {
    expect(rankBar(88)).toEqual({ left: 50, width: 38, below: false });
    expect(rankBar(20)).toEqual({ left: 20, width: 30, below: true });
    expect(rankBar(50).width).toBe(0);
  });
});
