import { describe, it, expect } from 'vitest';
import { FRESH_INTAKE, intakeEvent } from './eventIntake';
import { nextPlayerId } from './playerIdentity';

// This ref drives expandEvent's player/enemy side split, so a wrong answer doesn't just mislabel the nameplate —
// it attributes the player's own moves and damage to the enemy side of the screen. Keyed on the creature id, so
// same-named creatures (a wild PIDGEY vs your PIDGEY, a bench twin) can't be confused.
describe('nextPlayerId — which creature is "the player"', () => {
  it('BattleStarted names the encounter lead outright', () => {
    expect(nextPlayerId('BattleStarted', { playerName: 'SQUIRTLE', playerId: 9 }, 4)).toBe(9);
  });

  it('CreatureSwitchedIn retargets onto whoever took the field', () => {
    expect(nextPlayerId('CreatureSwitchedIn', { name: 'PIKACHU', id: 12 }, 4)).toBe(12);
  });

  // A lead swap moves nobody onto the field, so no CreatureSwitchedIn follows to do this.
  it('LeadChanged retargets on an out-of-battle lead reassignment', () => {
    expect(nextPlayerId('LeadChanged', { name: 'BLASTOISE', id: 15 }, 4)).toBe(15);
  });

  // The name-keyed version needed a guard here (an evolution renames the creature in place, and arrives for bench
  // members too, so an unguarded retarget handed the player identity to a bench creature). The id is stable across
  // a rename, so no event about an evolution can change who the player is — and a same-named bench twin evolving
  // is no longer a special case.
  it('CreatureEvolved never changes who the player is — whichever creature evolved', () => {
    const evolved = { fromName: 'PIDGEY', toName: 'PIDGEOTTO', creatureId: 4 };
    expect(nextPlayerId('CreatureEvolved', evolved, 4)).toBe(4); // the on-field creature evolved
    expect(nextPlayerId('CreatureEvolved', { ...evolved, creatureId: 8 }, 4)).toBe(4); // a same-named bench twin did
  });

  // The reconnect replay sends the cached BattleStarted (the ORIGINAL lead) then the latest TurnStarted; without
  // this, a page refresh after a mid-battle switch-in leaves the ref on the outgoing creature, so the switched-in
  // creature's lunge/shake/HP are attributed to the enemy side until the next BattleStarted.
  it('TurnStarted restates the player — the self-correction for a stale replayed BattleStarted', () => {
    let id = 0;
    id = nextPlayerId('BattleStarted', { playerName: 'CHARMANDER', playerId: 4 }, id); // replay: original lead
    expect(id).toBe(4);
    id = nextPlayerId('TurnStarted', { playerName: 'SQUIRTLE', playerId: 9, enemyId: 6 }, id); // who's fighting now
    expect(id).toBe(9);
  });

  it('any other event leaves the current player unchanged', () => {
    expect(nextPlayerId('MoveUsed', { attackerName: 'PIDGEY', attackerId: 2 }, 4)).toBe(4);
  });
});

describe('evolution morph target', () => {
  // The scene owns one player sprite, so the morph must fire only for the creature it shows.
  const play = (events: [string, Record<string, unknown>][]) => {
    let intake = FRESH_INTAKE;
    const morphs: number[] = [];
    for (const [type, payload] of events) {
      const step = intakeEvent(intake, type, payload, { enemyId: 0, biomeName: '' });
      if (!step) continue;
      intake = step.intake;
      for (const s of step.expansion.steps ?? [])
        if (s.kind === 'emit' && s.command.type === 'playEvolutionAnimation') morphs.push(s.command.toSpeciesId);
    }
    return morphs;
  };
  const started: [string, Record<string, unknown>] = ['BattleStarted', {
    playerName: 'CHARMANDER', playerId: 4, playerSpeciesId: 4, enemyName: 'PIDGEY', enemyId: 9, enemySpeciesId: 16, enemyLevel: 5,
  }];
  const evolved = (creatureId: number, toSpeciesId: number): [string, Record<string, unknown>] => ['CreatureEvolved', {
    fromName: 'A', toName: 'B', creatureId, fromSpeciesId: 1, toSpeciesId, toSpeciesName: 'B',
  }];

  it('morphs only the on-field creature when several members evolve after one win', () => {
    expect(play([started, evolved(7, 38), evolved(4, 5), evolved(8, 17)])).toEqual([5]);
  });

  it.each(['CreatureSwitchedIn', 'LeadChanged'])('follows a %s: the new one morphs, the old one no longer does', type => {
    const swap: [string, Record<string, unknown>] = [type, { id: 7, name: 'VULPIX', speciesId: 37, level: 5, hp: 1, maxHp: 1, status: 'None' }];
    expect(play([started, swap, evolved(4, 5), evolved(7, 38)])).toEqual([38]);
  });
});
