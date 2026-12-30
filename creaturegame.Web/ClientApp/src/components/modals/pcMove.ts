import type { StoragePrompt } from '../../hooks/battleReducer';

/** A PC move, naming creatures by id. */
export type PcMove =
  | { kind: 'store'; id: number }
  | { kind: 'takeOut'; id: number }
  | { kind: 'swap'; storeId: number; takeOutId: number };

export interface PcChoice {
  label: 'STORE' | 'TAKE OUT' | 'SWAP';
  hint: string;
  /** Null when the picked cards allow no move. */
  move: PcMove | null;
}

export function pcChoice(prompt: StoragePrompt, partyId: number | null, storedId: number | null): PcChoice {
  const member = prompt.party.find(m => m.id === partyId);
  const stored = prompt.stored.find(m => m.id === storedId);

  const lastStanding = member !== undefined && !prompt.party.some(m => m.id !== member.id && m.hp > 0);
  const lastHint = `${member?.name} is the last one who can fight.`;

  if (member && stored) {
    if (lastStanding && stored.hp <= 0) return { label: 'SWAP', hint: lastHint, move: null };
    return {
      label: 'SWAP',
      hint: `Swap ${member.name} for ${stored.name}?`,
      move: { kind: 'swap', storeId: member.id, takeOutId: stored.id },
    };
  }
  if (stored) {
    const full = prompt.party.length >= prompt.partyCapacity;
    return {
      label: 'TAKE OUT',
      hint: full ? `Your party is full. Pick who to swap for ${stored.name}.` : `Take out ${stored.name}?`,
      move: full ? null : { kind: 'takeOut', id: stored.id },
    };
  }
  if (member) {
    const full = prompt.stored.length >= prompt.pcCapacity;
    return {
      label: 'STORE',
      hint: lastStanding ? lastHint
        : full ? `The PC is full. Pick who to swap for ${member.name}.`
        : `Store ${member.name}?`,
      move: lastStanding || full ? null : { kind: 'store', id: member.id },
    };
  }
  return { label: 'STORE', hint: 'Pick a Pokémon to store or take out.', move: null };
}
