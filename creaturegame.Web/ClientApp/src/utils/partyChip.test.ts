import { describe, it, expect } from 'vitest';
import { partyChipTag } from './partyChip';

const benched = { hp: 20, status: 'None', isLead: false };

describe('partyChipTag', () => {
  it.each([
    ['Sleep', 'SLP'],
    ['Poison', 'PSN'],
    ['BadPoison', 'PSN'],
    ['Burn', 'BRN'],
    ['Freeze', 'FRZ'],
    ['Paralysis', 'PAR'],
  ])('labels a benched member with %s as %s', (status, tag) => {
    expect(partyChipTag({ ...benched, status })).toBe(tag);
  });

  it('gives a healthy benched member no label', () => {
    expect(partyChipTag(benched)).toBeNull();
  });

  it('shows FNT over a status at 0 HP', () => {
    expect(partyChipTag({ ...benched, hp: 0, status: 'Poison' })).toBe('FNT');
  });

  it('shows LEAD over a status', () => {
    expect(partyChipTag({ ...benched, isLead: true, status: 'Burn' })).toBe('LEAD');
  });
});
