import { describe, it, expect } from 'vitest';
import { createElement } from 'react';
import { renderToStaticMarkup } from 'react-dom/server';
import { presentationFor, type LevelUpRow } from '../generations/presentation';
import { LevelUpStatPanel } from './LevelUpStatPanel';

const panel = {
  creatureName: 'SPARKY',
  level: 33,
  gains: { maxHp: 1, attack: 2, defense: 3, special: 4, speed: 5 },
  totals: { maxHp: 101, attack: 102, defense: 103, special: 104, speed: 105 },
};

function renderedRows(rows: readonly LevelUpRow[]): string[][] {
  const html = renderToStaticMarkup(createElement(LevelUpStatPanel, { panel, rows }));
  return [...html.matchAll(/<tr>(.*?)<\/tr>/g)].map(([, row]) =>
    [...row.matchAll(/<td[^>]*>(.*?)<\/td>/g)].map(([, cell]) => cell));
}

describe('LevelUpStatPanel', () => {
  it("lists Gen 1's four stats in pokered's order without HP, each with its own gain and total", () => {
    expect(renderedRows(presentationFor('One').levelUpRows)).toEqual([
      ['ATTACK', '+2', '102'],
      ['DEFENSE', '+3', '103'],
      ['SPEED', '+5', '105'],
      ['SPECIAL', '+4', '104'],
    ]);
  });

  it("renders another generation's row list as given", () => {
    expect(renderedRows([{ stat: 'speed', label: 'SPD' }, { stat: 'maxHp', label: 'HP' }])).toEqual([
      ['SPD', '+5', '105'],
      ['HP', '+1', '101'],
    ]);
  });
});
