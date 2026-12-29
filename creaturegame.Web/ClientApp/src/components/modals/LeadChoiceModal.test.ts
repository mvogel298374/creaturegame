import { describe, it, expect, vi } from 'vitest';
import type { ReactElement } from 'react';
import { LeadChoiceModal } from './LeadChoiceModal';
import type { PartyMember } from '../../battle/timeline';

type Card = ReactElement<{ disabled: boolean; note?: string; onClick: () => void }>;

const member = (name: string, hp: number, isLead: boolean) =>
  ({ name, speciesId: 1, level: 10, hp, maxHp: 30, isLead }) as PartyMember;

function cardsOf(party: PartyMember[], onChoose = vi.fn()): Card[] {
  const modal = LeadChoiceModal({ party, onChoose }) as ReactElement<{ children: ReactElement<{ children: Card[] }>[] }>;
  return modal.props.children.at(-1)!.props.children;
}

describe('the lead choice', () => {
  it('blocks a fainted member and leaves the others open', () => {
    const cards = cardsOf([member('A', 30, true), member('B', 0, false), member('C', 1, false)]);
    expect(cards.map(c => c.props.disabled)).toEqual([false, true, false]);
    expect(cards.map(c => c.props.note)).toEqual([' · current', ' · FNT', undefined]);
  });

  it('answers with the picked slot', () => {
    const onChoose = vi.fn();
    cardsOf([member('A', 30, true), member('B', 5, false)], onChoose)[1].props.onClick();
    expect(onChoose).toHaveBeenCalledWith(1);
  });
});
