import { describe, it, expect } from 'vitest';
import { partyChipTag } from './partyChip';

const benched = { hp: 20, status: 'None', isLead: false };

describe('partyChipTag', () => {
  it('labels a benched member with its status', () => {
    expect(partyChipTag({ ...benched, status: 'BadPoison' })).toBe('PSN');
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
