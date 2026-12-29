import { describe, it, expect } from 'vitest';
import { bossAt, bossTitle, bossTrainerName, nextBossNodeActive } from './bossTrainer';

describe('bossTrainerName — themed gate-boss name', () => {
  it('is deterministic for the same biome + node plan (so the ladder does not flicker)', () => {
    const a = bossTrainerName('scorched-caldera', 'Fire', ['WildBattle', 'Shop', 'BossBattle']);
    const b = bossTrainerName('scorched-caldera', 'Fire', ['WildBattle', 'Shop', 'BossBattle']);
    expect(a).toBe(b);
  });

  it('draws the name from the biome primary type pool', () => {
    const firePool = ['Scorch', 'Cinder', 'Ember', 'Ignatia', 'Pyra', 'Ashlin'];
    const name = bossTrainerName('any-fire-biome', 'Fire', ['BossBattle']);
    expect(firePool).toContain(name);
  });

  it('varies with the node plan (per-run randomised) even for the same biome', () => {
    // Different revealed plans should be able to produce different names — pin that the seed includes the
    // plan, not just the biome id, by finding two plans that diverge (guaranteed across the small pool).
    const names = new Set(
      [
        ['BossBattle'],
        ['WildBattle', 'BossBattle'],
        ['Shop', 'WildBattle', 'BossBattle'],
        ['EliteBattle', 'Treasure', 'BossBattle'],
        ['Mystery', 'WildBattle', 'Shop', 'BossBattle'],
      ].map(plan => bossTrainerName('same-biome', 'Water', plan)),
    );
    expect(names.size).toBeGreaterThan(1);
  });

  it('falls back to the generic pool for an unknown / missing type', () => {
    const generic = ['Marsh', 'Quill', 'Sable', 'Vale', 'Rex', 'Nova'];
    expect(generic).toContain(bossTrainerName('mystery-zone', undefined, ['BossBattle']));
    expect(generic).toContain(bossTrainerName('mystery-zone', 'Steel', ['BossBattle'])); // no Gen-1 Steel pool
  });
});

describe('bossAt — who waits at the end of a place', () => {
  const leg = (shift: number) => ({
    landName: 'Pallet Town to Pewter City',
    biomes: [
      ...['a', 'b', 'c', 'd', 'e', 'f', 'g', 'h'].map((id, i) => ({ id, types: ['Normal'], x: i, y: shift })),
      { id: 'gym', types: ['Rock'], x: 9, y: shift, leaderName: 'Brock' },
    ],
  });
  const plan = ['WildBattle', 'BossBattle'];
  const names = (shift: number) =>
    leg(shift).biomes.slice(0, -1).map(b => bossAt(leg(shift), b.id, plan).name);

  it('never gives two places of a leg the same name, even past one type pool', () => {
    for (let shift = 0; shift < 50; shift++) expect(new Set(names(shift)).size).toBe(8);
  });

  it('keeps a leg\'s names for the whole run and varies them between runs', () => {
    expect(names(1)).toEqual(names(1));
    expect(bossAt(leg(1), 'c', []).name).toBe(names(1)[2]);
    expect(new Set([0, 1, 2, 3, 4, 5].map(s => names(s).join())).size).toBeGreaterThan(1);
  });

  it('gives the gym its real Leader', () => {
    const boss = bossAt(leg(0), 'gym', ['BossBattle']);
    expect(boss).toEqual({ name: 'Brock', isLeader: true });
    expect(bossTitle(boss)).toBe('Leader Brock');
  });

  it('leaves an island\'s names to the biome and its plan', () => {
    const island = { landName: null, biomes: leg(0).biomes.slice(0, -1) };
    const boss = bossAt(island, 'c', plan);
    expect(boss).toEqual({ name: bossTrainerName('c', 'Normal', plan), isLeader: false });
    expect(bossTitle(boss)).toBe(`Trainer ${boss.name}`);
  });
});

describe('nextBossNodeActive — the boss framing flag', () => {
  it('follows each RunNodeEntered', () => {
    expect(nextBossNodeActive('RunNodeEntered', { kind: 'BossBattle' }, false)).toBe(true);
    expect(nextBossNodeActive('RunNodeEntered', { kind: 'WildBattle' }, true)).toBe(false);
  });

  // A refresh mid-boss replays no RunNodeEntered; the snapshot arrives before the replayed BattleStarted.
  it('is restored by a RunMapSnapshot on a reconnect', () => {
    expect(nextBossNodeActive('RunMapSnapshot', { currentNodeKind: 'BossBattle' }, false)).toBe(true);
    expect(nextBossNodeActive('RunMapSnapshot', { currentNodeKind: null }, true)).toBe(false);
  });

  it('is left alone by any other event', () => {
    expect(nextBossNodeActive('BattleStarted', {}, true)).toBe(true);
  });
});
