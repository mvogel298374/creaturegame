import { describe, it, expect, vi, beforeEach } from 'vitest';
import { useState, type ReactElement, type ReactNode } from 'react';
import { battleReducer, initialState, type StoragePrompt } from '../../hooks/battleReducer';
import type { PartyMember } from '../../battle/timeline';
import { AcquisitionModal } from './AcquisitionModal';
import { NicknameModal } from './NicknameModal';
import { StorageModal } from './StorageModal';
import { pcChoice } from './pcMove';

vi.mock('react', async orig => ({ ...(await orig<typeof import('react')>()), useState: vi.fn() }));
const stubState = vi.mocked(useState as (init: unknown) => [unknown, (v: unknown) => void]);

const mon = (id: number, hp = 20) =>
  ({ id, name: `M${id}`, speciesId: 1, level: 5, hp, maxHp: 20, status: 'None', isLead: id === 1 }) as PartyMember;
const prompt = (party: PartyMember[], stored: PartyMember[], pcCapacity = 240): StoragePrompt =>
  ({ party, stored, partyCapacity: 6, pcCapacity });
const full = [1, 2, 3, 4, 5, 6].map(id => mon(id));

type Button = ReactElement<{ children: ReactNode; disabled?: boolean; onClick: () => void }>;
const buttons = (node: ReactNode): Button[] => {
  if (Array.isArray(node)) return node.flatMap(buttons);
  if (!node || typeof node !== 'object' || !('props' in node)) return [];
  return node.type === 'button' ? [node as Button] : buttons((node.props as { children?: ReactNode }).children);
};

beforeEach(() => {
  stubState.mockReset();
  stubState.mockImplementation(init => [init, vi.fn()]);
});

describe('what the picked cards allow in the PC', () => {
  it('stores a member, takes one out, or swaps two, naming them by id', () => {
    const open = prompt([mon(1), mon(2)], [mon(9)]);
    expect(pcChoice(open, 2, null)).toMatchObject({ label: 'STORE', move: { kind: 'store', id: 2 } });
    expect(pcChoice(open, null, 9)).toMatchObject({ label: 'TAKE OUT', move: { kind: 'takeOut', id: 9 } });
    expect(pcChoice(open, 2, 9)).toMatchObject({ label: 'SWAP', move: { kind: 'swap', storeId: 2, takeOutId: 9 } });
    expect(pcChoice(open, null, null).move).toBeNull();
  });

  it('keeps the last one who can fight, but lets it be swapped', () => {
    const open = prompt([mon(1), mon(2, 0)], [mon(9)]);
    expect(pcChoice(open, 1, null).move).toBeNull();
    expect(pcChoice(open, 2, null).move).not.toBeNull();
    expect(pcChoice(open, 1, 9).move).not.toBeNull();
    expect(pcChoice(prompt([mon(1), mon(2, 0)], [mon(9, 0)]), 1, 9).move).toBeNull();
    expect(pcChoice(prompt([mon(1), mon(2)], [mon(9, 0)]), 1, 9).move).not.toBeNull();
  });

  it('only swaps when the party or the PC is full', () => {
    expect(pcChoice(prompt(full, [mon(9)]), null, 9).move).toBeNull();
    expect(pcChoice(prompt(full, [mon(9)]), 2, 9).move).not.toBeNull();
    expect(pcChoice(prompt([mon(1), mon(2)], [mon(9)], 1), 2, null).move).toBeNull();
    expect(pcChoice(prompt([mon(1), mon(2)], [mon(9)], 1), 2, 9).move).not.toBeNull();
  });
});

describe('the PC screen', () => {
  it('sends the move and clears both picks; DONE closes it', () => {
    const [pickParty, pickStored] = [vi.fn(), vi.fn()];
    stubState.mockReturnValueOnce([2, pickParty]).mockReturnValueOnce([9, pickStored]);
    const onMove = vi.fn();
    const onDone = vi.fn();
    const [move, done] = buttons(
      StorageModal({ prompt: prompt([mon(1), mon(2)], [mon(9)]), name: 'PC', onMove, onDone }),
    );
    move.props.onClick();
    expect(onMove).toHaveBeenCalledWith({ kind: 'swap', storeId: 2, takeOutId: 9 });
    expect(pickParty).toHaveBeenCalledWith(null);
    expect(pickStored).toHaveBeenCalledWith(null);
    done.props.onClick();
    expect(onDone).toHaveBeenCalledOnce();
  });

  it('stays open across moves, and a late move does not reopen it', () => {
    const opened = battleReducer(initialState, { type: 'SHOW_STORAGE', ...prompt([mon(1)], [mon(9)]) });
    const moved = battleReducer(opened, { type: 'STORAGE_CHANGED', party: [mon(1), mon(9)], stored: [] });
    expect(moved.storage).toEqual(prompt([mon(1), mon(9)], []));
    const closed = battleReducer(moved, { type: 'HIDE_STORAGE' });
    expect(battleReducer(closed, { type: 'STORAGE_CHANGED', party: [], stored: [] }).storage).toBeNull();
  });
});

describe('the join offer with a full party', () => {
  const offer = (partyFull: boolean, pcFull = false) => ({
    source: 'BossCatch', speciesId: 16, name: 'PIDGEY', level: 5, types: ['Normal'], maxHp: 20, partyFull, pcFull, party: full,
  });
  const labels = (el: ReactElement) => buttons(el).map(b => b.props.children);

  it('offers release, PC and decline; with room it stays add or decline', () => {
    expect(labels(AcquisitionModal({ prompt: offer(true), onRespond: vi.fn() })))
      .toEqual(['RELEASE A MEMBER', 'SEND TO PC', 'DECLINE']);
    expect(labels(AcquisitionModal({ prompt: offer(false), onRespond: vi.fn() }))).toEqual(['ADD', 'DECLINE']);
  });

  it('greys out SEND TO PC when the PC is full', () => {
    const pc = (pcFull: boolean) => buttons(AcquisitionModal({ prompt: offer(true, pcFull), onRespond: vi.fn() }))[1];
    expect(pc(true).props.disabled).toBe(true);
    expect(pc(false).props.disabled).toBe(false);
  });

  it('asks for a nickname, then sends the newcomer to the PC', () => {
    const onRespond = vi.fn();
    stubState.mockReturnValueOnce(['naming', vi.fn()]).mockReturnValueOnce([null, vi.fn()]).mockReturnValueOnce([true, vi.fn()]);
    const el = AcquisitionModal({ prompt: offer(true), onRespond }) as ReactElement<{ onDone: (n: string) => void }>;
    expect(el.type).toBe(NicknameModal);
    el.props.onDone('Sparky');
    expect(onRespond).toHaveBeenCalledWith(true, null, 'Sparky', true);
  });
});
