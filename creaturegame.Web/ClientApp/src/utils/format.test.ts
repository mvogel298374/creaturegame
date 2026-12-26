import { describe, it, expect } from 'vitest';
import { formatMoveName, formatDamageRange, formatStage, formatStatus, statusTag } from './format';

describe('formatMoveName', () => {
  it('uppercases and de-hyphenates a move slug', () => {
    expect(formatMoveName('fury-attack')).toBe('FURY ATTACK');
    expect(formatMoveName('dig')).toBe('DIG');
  });

  it('passes the empty-slot placeholder and empty string through unchanged', () => {
    // The move menu renders '---' for an empty slot; it must not become a formatted label.
    expect(formatMoveName('---')).toBe('---');
    expect(formatMoveName('')).toBe('');
  });
});

describe('formatDamageRange', () => {
  it('formats low–high, collapses an exact amount, and is null without a range', () => {
    expect(formatDamageRange(32, 38)).toBe('32–38');
    expect(formatDamageRange(40, 40)).toBe('40');
    expect(formatDamageRange(null, null)).toBeNull();
    expect(formatDamageRange(undefined, 5)).toBeNull();
  });
});

describe('statusTag', () => {
  it.each([
    ['Sleep', 'SLP'],
    ['Poison', 'PSN'],
    ['BadPoison', 'PSN'],
    ['Burn', 'BRN'],
    ['Freeze', 'FRZ'],
    ['Paralysis', 'PAR'],
  ])('reads %s as %s', (status, tag) => {
    expect(statusTag(status)).toBe(tag);
  });

  it('gives no word without a status', () => {
    expect(statusTag('None')).toBeNull();
    expect(statusTag('')).toBeNull();
  });
});

describe('formatStatus', () => {
  it('reads FNT at 0 HP, with or without a stored status', () => {
    expect(formatStatus('None', 0)).toBe('FNT');
    expect(formatStatus('Poison', 0)).toBe('FNT');
  });

  it('reads the status, or OK without one, while the creature stands', () => {
    expect(formatStatus('Poison', 1)).toBe('PSN');
    expect(formatStatus('BadPoison', 1)).toBe('PSN');
    expect(formatStatus('None', 1)).toBe('OK');
  });
});

describe('formatStage', () => {
  it('signs a raised or lowered stage and leaves zero bare', () => {
    expect(formatStage(2)).toBe('+2');
    expect(formatStage(-1)).toBe('−1');
    expect(formatStage(0)).toBe('0');
  });
});
