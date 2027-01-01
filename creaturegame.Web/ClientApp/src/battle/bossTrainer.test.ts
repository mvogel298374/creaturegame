import { describe, it, expect } from 'vitest';
import { bossTitle, nextBossArrival, NO_BOSS_ARRIVAL } from './bossTrainer';

const BROCK = { name: 'Brock', trainerClass: 'leader', isLeader: true };

describe('bossTitle', () => {
  it('calls a Leader a Leader and anyone else a Trainer', () => {
    expect(bossTitle(BROCK)).toBe('Leader Brock');
    expect(bossTitle({ name: 'Pyra', isLeader: false })).toBe('Trainer Pyra');
  });
});

describe('nextBossArrival', () => {
  const arrive = (events: [string, Record<string, unknown>][]) =>
    events.reduce((view, [type, payload]) => nextBossArrival(type, payload, view), NO_BOSS_ARRIVAL);
  const gym: [string, Record<string, unknown>][] =
    [['BiomeEntered', { biomeName: 'Pewter Gym' }], ['BiomeNodePlanRevealed', { nodeKinds: ['BossBattle'], boss: BROCK }]];

  it('takes the boss the plan names', () => {
    expect(arrive(gym)).toEqual({ biomeName: 'Pewter Gym', boss: BROCK });
  });

  it('forgets them in the next place and on the next map', () => {
    expect(arrive([...gym, ['BiomeEntered', { biomeName: 'Route 3' }]])).toEqual({ biomeName: 'Route 3', boss: null });
    expect(arrive([...gym, ['RegionMapRevealed', {}]])).toEqual(NO_BOSS_ARRIVAL);
  });
});
