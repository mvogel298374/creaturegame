import { describe, it, expect } from 'vitest';
import battleCss from './BattleScreen.css?raw';
import indexCss from '../index.css?raw';
import { contrast } from '../utils/contrast';

const HEX = '(#[0-9a-fA-F]{3,6})';
const token = (name: string) => indexCss.match(new RegExp(`${name}:\\s*${HEX}`))?.[1] ?? '';

// The declaration block of a rule whose selector list ends in the given Gen 1 selector.
const gen1Rule = (selector: string) =>
  battleCss.match(new RegExp(`\\[data-generation="gen1"\\] \\${selector} \\{([^}]*)\\}`))?.[1] ?? '';

describe('Gen 1 battle colours', () => {
  it.each(['super', 'immune', 'loot', 'event'])('gives the %s log line its own colour, at least 4.5:1 on the log box', tone => {
    const color = gen1Rule(`.log-line--${tone}`).match(new RegExp(`color: ${HEX}`))?.[1] ?? '';
    expect(contrast(color, token('--ks-fill'))).toBeGreaterThanOrEqual(4.5);
  });

  it('dims the not-very-effective log line, at least 4.5:1 on the log box', () => {
    expect(gen1Rule('.log-line--weak')).toContain('var(--ks-dim)');
    expect(contrast(token('--ks-dim'), token('--ks-fill'))).toBeGreaterThanOrEqual(4.5);
  });

  it.each(['sleep', 'badpoison', 'burn', 'freeze'])('gives the %s badge a white label of at least 4.5:1', status => {
    const bg = gen1Rule(`.status-badge--${status}`).match(new RegExp(`background: ${HEX}`))?.[1] ?? '';
    expect(contrast(bg, '#fff')).toBeGreaterThanOrEqual(4.5);
  });
});
