import { describe, it, expect } from 'vitest';
import { TYPE_COLORS } from './TypeBadge';
import { contrast } from '../utils/contrast';

describe('TYPE_COLORS', () => {
  it('gives every type badge a label contrast of at least 4.5:1 (WCAG AA)', () => {
    const failing = Object.entries(TYPE_COLORS)
      .map(([type, { bg, text }]) => ({ type, ratio: contrast(bg, text) }))
      .filter(r => r.ratio < 4.5);
    expect(failing).toEqual([]);
  });

  it('measures contrast correctly (black on white is 21:1, white on white 1:1)', () => {
    expect(contrast('#000', '#fff')).toBeCloseTo(21, 5);
    expect(contrast('#fff', '#fff')).toBeCloseTo(1, 5);
  });
});
