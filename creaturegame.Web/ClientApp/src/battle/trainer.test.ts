import { describe, it, expect } from 'vitest';
import { presentationFor } from '../generations/presentation';
import { GENERIC, NAMES_BY_TYPE, bossTrainerName, type BossArrival } from './bossTrainer';
import { nextStop, NO_STOP, trainerAt, type Stop } from './trainer';

const cast = presentationFor('One').trainers;
const PLAN = ['WildBattle', 'EliteBattle', 'WildBattle', 'EliteBattle', 'BossBattle'];
const at = (types: string[], extra: object = {}, nodePlan = PLAN): BossArrival => ({
  map: { landName: null, biomes: [{ id: 'here', types, x: 0, y: 0, ...extra }] },
  biomeId: 'here', biomeName: 'Here', nodePlan,
});
const elite = (number: number): Stop => ({ kind: 'EliteBattle', number });
const BOSS: Stop = { kind: 'BossBattle', number: 5 };

describe('trainerAt — who stands at a stop', () => {
  it('has nobody at a wild fight', () => {
    expect(trainerAt(at(['Bug']), { kind: 'WildBattle', number: 1 }, cast)).toBeNull();
    expect(trainerAt(at(['Bug']), NO_STOP, cast)).toBeNull();
  });

  it('puts a class of the place\'s main type at an Elite stop, the same one every time', () => {
    const classes = cast.classesByType.Bug.map(c => c.name);
    const titles = Array.from({ length: 20 }, (_, i) => trainerAt(at(['Bug', 'Poison']), elite(i), cast)!.title);
    for (const title of titles) expect(classes).toContain(title);
    expect(new Set(titles).size).toBeGreaterThan(1);
    expect(trainerAt(at(['Bug', 'Poison']), elite(2), cast)!.title).toBe(titles[2]);
  });

  it('falls back to the other classes for a type without a list', () => {
    expect(cast.otherClasses.map(c => c.name)).toContain(trainerAt(at(['Steel']), elite(1), cast)!.title);
  });

  it('gives a boss their invented name and that name\'s picture', () => {
    const name = bossTrainerName('here', 'Fire', PLAN);
    expect(trainerAt(at(['Fire']), BOSS, cast)).toEqual({
      title: `Trainer ${name}`,
      picture: cast.bosses[name].picture,
      wantsToFight: `Trainer ${name} wants to fight!`,
      sentOut: `Trainer ${name} sent out {POKEMON}!`,
    });
  });

  it('gives a Leader their own portrait', () => {
    const leader = trainerAt(at(['Rock'], { leaderName: 'Brock' }), BOSS, cast)!;
    expect(leader.title).toBe('Leader Brock');
    expect(leader.picture?.src).toContain('brock.png');
  });

  it('titles a Leader with the name in the generation\'s list', () => {
    const renamed = { ...cast, leaders: { Brock: { ...cast.leaders.Brock, name: 'Rocko' } } };
    expect(trainerAt(at(['Rock'], { leaderName: 'Brock' }), BOSS, renamed)!.wantsToFight).toBe('Leader Rocko wants to fight!');
  });

  it('keeps the lines for a trainer without a picture', () => {
    const unknown = trainerAt(at(['Rock'], { leaderName: 'Nobody' }), BOSS, cast)!;
    expect(unknown.picture).toBeUndefined();
    expect(unknown.wantsToFight).toBe('Leader Nobody wants to fight!');
  });
});

describe('the Gen 1 trainer pictures', () => {
  it('give every invented name a picture from its type\'s list', () => {
    const pools = [
      ...Object.entries(NAMES_BY_TYPE).map(([type, names]) => ({ names, classes: cast.classesByType[type] })),
      { names: GENERIC, classes: cast.otherClasses },
    ];
    for (const { names, classes } of pools)
      for (const name of names) expect(classes, name).toContain(cast.bosses[name]);
  });
});

describe('nextStop', () => {
  const play = (events: [string, Record<string, unknown>][]) =>
    events.reduce((stop, [type, payload]) => nextStop(type, payload, stop), NO_STOP);

  it('counts a place\'s stops and starts over in the next place', () => {
    const inPlace: [string, Record<string, unknown>][] = [
      ['BiomeEntered', {}], ['RunNodeEntered', { kind: 'WildBattle' }], ['BattleStarted', {}], ['RunNodeEntered', { kind: 'EliteBattle' }],
    ];
    expect(play(inPlace)).toEqual({ kind: 'EliteBattle', number: 2 });
    expect(play([...inPlace, ['BiomeEntered', {}], ['RunNodeEntered', { kind: 'WildBattle' }]])).toEqual({ kind: 'WildBattle', number: 1 });
  });

  it('is restored by the snapshot a refresh replays, so the same trainer is named', () => {
    expect(play([['RunMapSnapshot', { currentNodeKind: 'EliteBattle', nodesEntered: 2 }]])).toEqual(elite(2));
    expect(play([['RunMapSnapshot', { currentNodeKind: null, nodesEntered: 0 }]])).toEqual(NO_STOP);
  });
});
