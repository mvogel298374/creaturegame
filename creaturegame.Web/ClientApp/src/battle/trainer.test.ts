import { describe, it, expect } from 'vitest';
import { presentationFor } from '../generations/presentation';
import { nextStop, NO_STOP, trainerAt, type Stop } from './trainer';

const cast = presentationFor('One').trainers;
const BOSS: Stop = { kind: 'BossBattle', trainerClass: null };
const leader = (name: string) => ({ name, trainerClass: 'leader', isLeader: true });

describe('trainerAt — who stands at a stop', () => {
  it('has nobody at a wild fight', () => {
    expect(trainerAt(leader('Brock'), { kind: 'WildBattle', trainerClass: null }, cast)).toBeNull();
    expect(trainerAt(null, NO_STOP, cast)).toBeNull();
  });

  it('shows the class the server put at an Elite stop', () => {
    const elite = trainerAt(null, { kind: 'EliteBattle', trainerClass: 'bug-catcher' }, cast)!;
    expect(elite.title).toBe('BUG CATCHER');
    expect(elite.picture?.src).toContain('bugcatcher.png');
  });

  it('has nobody for a class the generation has no entry for', () => {
    expect(trainerAt(null, { kind: 'EliteBattle', trainerClass: 'unknown' }, cast)).toBeNull();
  });

  it('gives a boss their name and their class\'s picture', () => {
    expect(trainerAt({ name: 'Pyra', trainerClass: 'cooltrainer-f', isLeader: false }, BOSS, cast)).toEqual({
      title: 'Trainer Pyra',
      picture: cast.classes['cooltrainer-f'].picture,
      wantsToFight: 'Trainer Pyra wants to fight!',
      sentOut: 'Trainer Pyra sent out {POKEMON}!',
      defeated: '{PLAYER} defeated Trainer Pyra!',
    });
  });

  it('gives a Leader their own portrait', () => {
    const brock = trainerAt(leader('Brock'), BOSS, cast)!;
    expect(brock.title).toBe('Leader Brock');
    expect(brock.picture?.src).toContain('brock.png');
  });

  it('titles a Leader with the name in the generation\'s list', () => {
    const renamed = { ...cast, leaders: { Brock: { ...cast.leaders.Brock, name: 'Rocko' } } };
    expect(trainerAt(leader('Brock'), BOSS, renamed)!.wantsToFight).toBe('Leader Rocko wants to fight!');
  });

  it('keeps the lines for a trainer without a picture', () => {
    const unknown = trainerAt(leader('Nobody'), BOSS, cast)!;
    expect(unknown.picture).toBeUndefined();
    expect(unknown.wantsToFight).toBe('Leader Nobody wants to fight!');
  });
});

describe('nextStop', () => {
  const play = (events: [string, Record<string, unknown>][]) =>
    events.reduce((stop, [type, payload]) => nextStop(type, payload, stop), NO_STOP);

  it('follows the stops and starts over in the next place', () => {
    const inPlace: [string, Record<string, unknown>][] =
      [['BiomeEntered', {}], ['RunNodeEntered', { kind: 'EliteBattle', trainerClass: 'lass' }], ['BattleStarted', {}]];
    expect(play(inPlace)).toEqual({ kind: 'EliteBattle', trainerClass: 'lass' });
    expect(play([...inPlace, ['RunNodeEntered', { kind: 'WildBattle', trainerClass: null }]]))
      .toEqual({ kind: 'WildBattle', trainerClass: null });
    expect(play([...inPlace, ['BiomeEntered', {}]])).toEqual(NO_STOP);
  });

  it('is restored by the snapshot a refresh replays', () => {
    expect(play([['RunMapSnapshot', { currentNodeKind: 'EliteBattle', currentTrainerClass: 'lass' }]]))
      .toEqual({ kind: 'EliteBattle', trainerClass: 'lass' });
    expect(play([['RunMapSnapshot', { currentNodeKind: null, currentTrainerClass: null }]])).toEqual(NO_STOP);
  });
});
