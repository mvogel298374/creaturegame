import { describe, it, expect } from 'vitest';
import { Children, isValidElement, type ReactElement, type ReactNode } from 'react';
import { HpBar } from './HpBar';
import { XpBar } from './XpBar';
import { battleReducer, initialState, type BattleState } from '../hooks/battleReducer';
import type { Action } from '../battle/timeline';

type Fill = { key: string | null; width: string };

function fillOf(node: ReactNode): Fill | undefined {
  for (const child of Children.toArray(node)) {
    if (!isValidElement(child)) continue;
    const { className, style, children } = (child as ReactElement).props as {
      className?: string; style?: { width: string }; children?: ReactNode;
    };
    if (className?.startsWith('bar-fill')) return { key: child.key, width: style!.width };
    const inner = fillOf(children);
    if (inner) return inner;
  }
}

const bars = (s: BattleState) => ({
  hp: fillOf(HpBar({ id: s.playerId, hp: s.playerHp, maxHp: s.playerMaxHp }))!,
  xp: fillOf(XpBar({ owner: s.playerXpOwner, resets: s.playerXpResets, xp: s.playerXp, xpToNext: s.playerXpToNext }))!,
  foe: fillOf(HpBar({ id: s.enemyId, hp: s.enemyHp, maxHp: s.enemyMaxHp }))!,
});

const turn = (playerId: number, playerHp: number, xp: number, enemyHp = 40): Action => ({
  type: 'TURN_STARTED', turnNumber: 1,
  playerName: 'PIDGEY', playerId, enemyName: 'PIDGEY', enemyId: 2,
  playerHp, playerMaxHp: 100, playerStatus: 'None', playerXpThisLevel: xp, playerXpToNextLevel: 100,
  enemyHp, enemyMaxHp: 40, enemyStatus: 'None', moves: [], canSwitch: true, fightContinuesLock: false,
});

const play = (from: BattleState, ...actions: Action[]) => actions.reduce(battleReducer, from);

// A changed key makes React build a new element, which starts at its width instead of sliding to it.
describe('a nameplate bar', () => {
  const fighting = play(initialState, turn(1, 80, 60));

  it('keeps sliding for an XP gain and for HP loss on either side', () => {
    const after = play(fighting,
      { type: 'XP_GAIN', amount: 30 }, { type: 'UPDATE_HP', id: 1, hp: 50 }, { type: 'UPDATE_HP', id: 2, hp: 10 });

    expect(bars(after)).toEqual({
      hp: { key: bars(fighting).hp.key, width: '50%' },
      xp: { key: bars(fighting).xp.key, width: '90%' },
      foe: { key: bars(fighting).foe.key, width: '25%' },
    });
  });

  it('jumps from full to empty at every level-up, then slides to the leftover XP', () => {
    let state = fighting;
    for (const newLevel of [6, 9]) {
      const full = play(state, { type: 'XP_GAIN', amount: 500 });
      const empty = play(full, { type: 'LEVELED_UP', newLevel, xpToNextLevel: 200 });
      state = play(empty, { type: 'XP_SET', value: 50 });

      expect([bars(full).xp.width, bars(empty).xp.width, bars(state).xp.width]).toEqual(['100%', '0%', '25%']);
      expect(bars(empty).xp.key).not.toBe(bars(full).xp.key);
      expect(bars(state).xp.key).toBe(bars(empty).xp.key);
      expect(bars(empty).hp.key).toBe(bars(full).hp.key);
    }
  });

  it('jumps to the values of a Pokémon that is switched in, the XP once it is known', () => {
    const switched = play(fighting,
      { type: 'SWITCHED_IN', id: 7, name: 'PIDGEY', speciesId: 16, level: 5, hp: 20, maxHp: 100, status: 'None' });
    const nextTurn = play(switched, turn(7, 20, 10));

    expect(bars(switched).hp.width).toBe('20%');
    expect(bars(switched).hp.key).not.toBe(bars(fighting).hp.key);
    expect(bars(switched).xp).toEqual(bars(fighting).xp);
    expect(bars(nextTurn).xp.width).toBe('10%');
    expect(bars(nextTurn).xp.key).not.toBe(bars(fighting).xp.key);
    expect(bars(nextTurn).foe.key).toBe(bars(fighting).foe.key);
  });

  it('jumps to a full bar for the next foe, and to its real HP after a refresh', () => {
    const next = play(play(fighting, { type: 'UPDATE_HP', id: 2, hp: 0 }), {
      type: 'BATTLE_STARTED', playerName: 'PIDGEY', playerId: 1, playerSpeciesId: 16,
      enemyName: 'PIDGEY', enemyId: 3, enemySpeciesId: 16, enemyLevel: 5,
    });
    const refreshed = play(next, { ...turn(1, 80, 60, 10), enemyId: 3 } as Action);

    expect(bars(next).foe.width).toBe('100%');
    expect(bars(next).foe.key).not.toBe(bars(fighting).foe.key);
    expect(bars(refreshed).foe.width).toBe('25%');
    expect(bars(refreshed).foe.key).not.toBe(bars(next).foe.key);
  });
});
