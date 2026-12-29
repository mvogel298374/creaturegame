import { describe, it, expect } from 'vitest';
import {
  isReplayOfKnownState, afterAcceptedEvent, afterPromptAnswered, afterPromptRestored, type ReplayView,
} from './replayDedupe';

const fresh: ReplayView = { enemyId: 0, mapPlaces: null, arrivedBiomeId: null, planBiomeId: null, openPrompt: null };
const live: ReplayView = {
  enemyId: 7, mapPlaces: 'woods|marsh', arrivedBiomeId: 'phantom-marsh', planBiomeId: 'phantom-marsh', openPrompt: null,
};

describe('isReplayOfKnownState', () => {
  it('applies every replayed event to a freshly-mounted client (the refresh case)', () => {
    expect(isReplayOfKnownState('BattleStarted', { enemyId: 7 }, fresh)).toBe(false);
    expect(isReplayOfKnownState('BiomeEntered', { biomeId: 'phantom-marsh' }, fresh)).toBe(false);
    expect(isReplayOfKnownState('BiomeNodePlanRevealed', {}, fresh)).toBe(false);
  });

  it('skips a BattleStarted for the enemy already on screen, but not a new encounter', () => {
    expect(isReplayOfKnownState('BattleStarted', { enemyId: 7 }, live)).toBe(true);
    expect(isReplayOfKnownState('BattleStarted', { enemyId: 8 }, live)).toBe(false);
  });

  it('skips the map already drawn, but not the next course\'s', () => {
    const map = (...ids: string[]) => ({ biomes: ids.map(id => ({ id })) });
    expect(isReplayOfKnownState('RegionMapRevealed', map('woods', 'marsh'), live)).toBe(true);
    expect(isReplayOfKnownState('RegionMapRevealed', map('slope', 'cave'), live)).toBe(false);
    expect(isReplayOfKnownState('RegionMapRevealed', map('woods', 'marsh'), fresh)).toBe(false);
  });

  it('skips a BiomeEntered for the biome just entered, but not a hop to another (or back to a previous one)', () => {
    expect(isReplayOfKnownState('BiomeEntered', { biomeId: 'phantom-marsh' }, live)).toBe(true);
    expect(isReplayOfKnownState('BiomeEntered', { biomeId: 'meadow-trail' }, live)).toBe(false);
  });

  it('skips a node plan only when this biome already has one accepted', () => {
    expect(isReplayOfKnownState('BiomeNodePlanRevealed', {}, live)).toBe(true);
    expect(isReplayOfKnownState('BiomeNodePlanRevealed', {}, { ...live, planBiomeId: null })).toBe(false);
  });

  it('never skips TurnStarted — re-applying it is the replay self-correction — or unrelated events', () => {
    expect(isReplayOfKnownState('TurnStarted', { turnNumber: 3 }, live)).toBe(false);
    expect(isReplayOfKnownState('DamageDealt', {}, live)).toBe(false);
  });
});

describe('afterAcceptedEvent — the full replay sequence', () => {
  it('lets a genuine hop + plan through even though the previous biome had a plan, then skips their replay', () => {
    // Previous biome A fully set up; a genuine hop to B arrives, then B's plan (state would still show A's plan).
    let v: ReplayView = { enemyId: 7, mapPlaces: null, arrivedBiomeId: 'a', planBiomeId: 'a', openPrompt: null };
    expect(isReplayOfKnownState('BiomeEntered', { biomeId: 'b' }, v)).toBe(false);
    v = afterAcceptedEvent('BiomeEntered', { biomeId: 'b' }, v);
    expect(isReplayOfKnownState('BiomeNodePlanRevealed', {}, v)).toBe(false);
    v = afterAcceptedEvent('BiomeNodePlanRevealed', {}, v);
    // A reconnect now replays both — each is skipped.
    expect(isReplayOfKnownState('BiomeEntered', { biomeId: 'b' }, v)).toBe(true);
    expect(isReplayOfKnownState('BiomeNodePlanRevealed', {}, v)).toBe(true);
  });

  it('accepts a return to a previously-visited biome (A -> B -> A)', () => {
    let v: ReplayView = { enemyId: 7, mapPlaces: null, arrivedBiomeId: 'b', planBiomeId: 'b', openPrompt: null };
    expect(isReplayOfKnownState('BiomeEntered', { biomeId: 'a' }, v)).toBe(false);
    v = afterAcceptedEvent('BiomeEntered', { biomeId: 'a' }, v);
    expect(v).toEqual({ enemyId: 7, mapPlaces: null, arrivedBiomeId: 'a', planBiomeId: null, openPrompt: null });
  });

  it('leaves the trackers alone for other events', () => {
    expect(afterAcceptedEvent('TurnStarted', {}, live)).toBe(live);
  });
});

describe('logged prompts — skipped while open, shown again once answered', () => {
  const PROMPTS = [
    ['RecoveryOffered', 'recovery'],
    ['MoveReplacementRequired', 'moveReplacement'],
    ['EvolutionOffered', 'evolution'],
  ] as const;

  it.each(PROMPTS)('%s is skipped only while it is the open prompt', (eventType, key) => {
    expect(isReplayOfKnownState(eventType, {}, live)).toBe(false);
    const open = afterAcceptedEvent(eventType, {}, live);
    expect(isReplayOfKnownState(eventType, {}, open)).toBe(true);

    const answered = afterPromptAnswered(open, key);
    expect(isReplayOfKnownState(eventType, {}, answered)).toBe(false);

    expect(isReplayOfKnownState(eventType, {}, afterPromptRestored(answered, key))).toBe(true);
  });

  it('a different prompt type is never mistaken for the open one', () => {
    const open = afterAcceptedEvent('RecoveryOffered', {}, live);
    expect(isReplayOfKnownState('EvolutionOffered', {}, open)).toBe(false);
  });

  it('answering an unlogged prompt leaves the open one tracked, and restoring one sets nothing', () => {
    const open = afterAcceptedEvent('EvolutionOffered', {}, live);
    expect(afterPromptAnswered(open, 'rewardChoice')).toBe(open);
    expect(afterPromptRestored(live, 'rewardChoice')).toBe(live);
  });

  it('leaves the tracker alone for a prompt outside the logged three, or an inherited property name', () => {
    expect(afterAcceptedEvent('RewardChoiceOffered', {}, live)).toBe(live);
    expect(afterAcceptedEvent('constructor', {}, live)).toBe(live);
  });
});
