import { describe, it, expect, vi } from 'vitest';
import type { Jingle } from './jingle';
import { presentationFor } from '../generations/presentation';
import { bridge } from './PhaserBridge';
import {
  expandEvent, healSummary, createTimelineRunner, STAT_ARROW_MS, type ExpandContext, type Step, type Action,
} from './timeline';

describe('createTimelineRunner', () => {
  const waitStep = (ms: number): Step => ({ kind: 'wait', ms });
  const flush = () => new Promise<void>(r => setTimeout(r, 0));

  it('plays queued steps in order, bracketed by ANIMATING_START / ANIMATING_DONE', async () => {
    const actions: string[] = [];
    const ran: number[] = [];
    const runner = createTimelineRunner(a => actions.push(a.type), async s => { ran.push((s as { ms: number }).ms); });

    runner.enqueue([waitStep(1), waitStep(2)]);
    runner.enqueue([waitStep(3)]);
    await flush();

    expect(ran).toEqual([1, 2, 3]);
    expect(actions).toEqual(['ANIMATING_START', 'ANIMATING_DONE']);
  });

  it('stop() mid-drain runs no further step and ignores later enqueues, so leftovers never reach a newer scene', async () => {
    const actions: string[] = [];
    const ran: number[] = [];
    let release!: () => void;
    const runner = createTimelineRunner(a => actions.push(a.type), s => {
      ran.push((s as { ms: number }).ms);
      return ran.length === 1 ? new Promise<void>(r => { release = r; }) : Promise.resolve();
    });

    runner.enqueue([waitStep(1), waitStep(2), waitStep(3)]);
    await flush();
    runner.stop(); // BattleScreen unmounted while step 1 is in flight
    runner.enqueue([waitStep(4)]);
    release();
    await flush();

    expect(ran).toEqual([1]);
    expect(actions).toEqual(['ANIMATING_START']); // no closing DONE from a stopped runner
  });
});

// Ids used throughout: the player (MEWTWO) is 1; whoever it fights is 2.
const CTX = { playerId: 1 };

// ── helpers to read a timeline without caring about the exact wait/emit shape ──
const logLines = (steps: Step[] = []): string[] =>
  steps.filter((s): s is Extract<Step, { kind: 'dispatch' }> => s.kind === 'dispatch')
       .map(s => s.action)
       .filter((a): a is Extract<Action, { type: 'LOG' }> => a.type === 'LOG')
       .map(a => a.message);

const logTones = (steps: Step[] = []): (string | undefined)[] =>
  steps.filter((s): s is Extract<Step, { kind: 'dispatch' }> => s.kind === 'dispatch')
       .map(s => s.action)
       .filter((a): a is Extract<Action, { type: 'LOG' }> => a.type === 'LOG')
       .map(a => a.tone);

const kinds = (steps: Step[] = []): string[] => steps.map(s => s.kind);

// The dispatched actions (control-plane), for asserting reducer actions like SET_GOLD / SHOW_DROP.
const dispatched = (steps: Step[] = []): Action[] =>
  steps.filter((s): s is Extract<Step, { kind: 'dispatch' }> => s.kind === 'dispatch')
       .map(s => s.action);

const emits = (steps: Step[] = []) =>
  steps.filter((s): s is Extract<Step, { kind: 'emit' }> => s.kind === 'emit').map(s => s.command);

describe('expandEvent — move-name formatting', () => {
  it('formats the slug in "used" lines', () => {
    const { steps } = expandEvent('MoveUsed', { attackerName: 'MEWTWO', attackerId: 1, moveName: 'fury-attack' }, CTX);
    expect(logLines(steps)).toEqual(['MEWTWO used FURY ATTACK!']);
  });

  it('announces the move first, then beats, then plays the lunge (Gen 1 order)', () => {
    const { steps } = expandEvent('MoveUsed', { attackerName: 'MEWTWO', attackerId: 1, moveName: 'tackle' }, CTX);
    // dispatch(LOG "used") → wait → emit(return) → emit(lunge) → awaitAnim — text must precede animation.
    expect(kinds(steps)).toEqual(['dispatch', 'wait', 'emit', 'emit', 'awaitAnim']);
  });

  it('a rampage repeat turn says "is thrashing about!" in place of "used", then plays the lunge', () => {
    const { steps } = expandEvent('RampageContinues', { creatureName: 'NIDOKING', creatureId: 2, moveName: 'petal-dance' }, CTX);
    expect(logLines(steps)).toEqual(['NIDOKING is thrashing about!']);
    expect(kinds(steps)).toEqual(['dispatch', 'wait', 'emit', 'emit', 'awaitAnim']);
    expect(emits(steps)).toEqual([
      { type: 'returnToField', side: 'enemy' },
      { type: 'playMoveAnimation', attackerSide: 'enemy', targetSide: 'player' },
    ]);
  });

  it('a binder\'s later turn says "attack continues!" in place of "used", then plays the lunge', () => {
    const { steps } = expandEvent('BindingContinues', { creatureName: 'ARBOK', creatureId: 2, moveName: 'wrap' }, CTX);
    expect(logLines(steps)).toEqual(["ARBOK's attack continues!"]);
    expect(kinds(steps)).toEqual(['dispatch', 'wait', 'emit', 'emit', 'awaitAnim']);
    expect(emits(steps)).toEqual([
      { type: 'returnToField', side: 'enemy' },
      { type: 'playMoveAnimation', attackerSide: 'enemy', targetSide: 'player' },
    ]);
  });

  it('formats the slug in a move-named "missed" line', () => {
    const { steps } = expandEvent('MoveMissed', { attackerName: 'ARTICUNO', moveName: 'rolling-kick', line: 'MoveNamed' }, CTX);
    expect(logLines(steps)).toEqual(["ARTICUNO's ROLLING KICK missed!"]);
  });

  it('reads the Gen 1 immunity line for a no-effect move', () => {
    const { steps } = expandEvent('MoveHadNoEffect', { targetName: 'GENGAR', moveName: 'seismic-toss' }, CTX);
    expect(logLines(steps)).toEqual(["It doesn't affect GENGAR!"]);
  });

  it('reads the Gen 1 OHKO failure line for an unaffected one-hit KO', () => {
    const { steps } = expandEvent('MoveUnaffected', { targetName: 'JOLTEON', moveName: 'fissure', cause: 'OneHitKo' }, CTX);
    expect(logLines(steps)).toEqual(["JOLTEON's unaffected!"]);
  });

  it('reads the Gen 1 trainer-battle Roar failure line', () => {
    const { steps } = expandEvent('MoveUnaffected', { targetName: 'ONIX', moveName: 'roar', cause: 'ForceFlee' }, CTX);
    expect(logLines(steps)).toEqual(['ONIX is unaffected!']);
  });

  it('reads the Gen 1 "didn\'t affect" line for a failed wild Roar, not the immunity line', () => {
    const { steps } = expandEvent('MoveDidntAffect', { targetName: 'ONIX', moveName: 'roar' }, CTX);
    expect(logLines(steps)).toEqual(["It didn't affect ONIX!"]);
  });

  it('reads the Gen 1 "evaded attack!" line for a failed Leech Seed', () => {
    const { steps } = expandEvent('MoveEvaded', { targetName: 'BULBASAUR' }, CTX);
    expect(logLines(steps)).toEqual(['BULBASAUR evaded attack!']);
  });

  it('reads pokered\'s "Nothing happened!" for a stat already at its cap', () => {
    const { steps } = expandEvent('ButNothingHappened', { creatureName: 'GYARADOS' }, CTX);
    expect(logLines(steps)).toEqual(['Nothing happened!']);
  });

  it('reads the NoEffect Splash line', () => {
    const { steps } = expandEvent('SplashResolved', { creatureName: 'MAGIKARP', line: 'NoEffect' }, CTX);
    expect(logLines(steps)).toEqual(['No effect!']);
  });

  it('reads the ButNothingHappened Splash line', () => {
    const { steps } = expandEvent('SplashResolved', { creatureName: 'MAGIKARP', line: 'ButNothingHappened' }, CTX);
    expect(logLines(steps)).toEqual(['But nothing happened.']);
  });

  it('reads the no-moves-left line', () => {
    const { steps } = expandEvent('NoMovesLeft', { creatureName: 'PIKACHU', line: 'HasNoMovesLeft' }, CTX);
    expect(logLines(steps)).toEqual(['PIKACHU has no moves left!']);
  });

  it('reads the StartedSleeping Rest line, sets the sleep badge and plays the status sound', () => {
    const { steps } = expandEvent('Rested', { creatureName: 'SNORLAX', creatureId: 4, line: 'StartedSleeping', curedStatus: false }, CTX);
    expect(logLines(steps)).toEqual(['SNORLAX started sleeping!']);
    expect(steps).toContainEqual({ kind: 'dispatch', action: { type: 'UPDATE_STATUS', id: 4, status: 'Sleep' } });
    expect(steps).toContainEqual({ kind: 'emit', command: { type: 'playStatusSound' } });
  });

  it('reads the WentToSleep Rest line', () => {
    const { steps } = expandEvent('Rested', { creatureName: 'SNORLAX', creatureId: 4, line: 'WentToSleep', curedStatus: false }, CTX);
    expect(logLines(steps)).toEqual(['SNORLAX went to sleep!']);
  });

  it('reads the became-healthy Rest line whatever the profile line', () => {
    for (const line of ['StartedSleeping', 'WentToSleep']) {
      const { steps } = expandEvent('Rested', { creatureName: 'SNORLAX', creatureId: 4, line, curedStatus: true }, CTX);
      expect(logLines(steps)).toEqual(['SNORLAX fell asleep and became healthy!']);
    }
  });

  it('narrates the Substitute lifecycle (created, soak a hit, break)', () => {
    expect(logLines(expandEvent('SubstituteCreated', { creatureName: 'CHANSEY', substituteHp: 90 }, CTX).steps))
      .toEqual(['It created a SUBSTITUTE!']);
    expect(logLines(expandEvent('SubstituteAbsorbedHit', { creatureName: 'CHANSEY', substituteHpAfter: 40 }, CTX).steps))
      .toEqual(['The SUBSTITUTE took damage for CHANSEY!']);
    expect(logLines(expandEvent('SubstituteBroke', { creatureName: 'CHANSEY' }, CTX).steps))
      .toEqual(["CHANSEY's SUBSTITUTE broke!"]);
  });

  it('narrates why a Substitute could not be raised', () => {
    expect(logLines(expandEvent('SubstituteAlreadyUp', { creatureName: 'CHANSEY' }, CTX).steps))
      .toEqual(['CHANSEY has a SUBSTITUTE!']);
    expect(logLines(expandEvent('SubstituteTooWeak', {}, CTX).steps))
      .toEqual(['Too weak to make a SUBSTITUTE!']);
  });

  it('narrates the alternate Substitute lines (made, faded)', () => {
    expect(logLines(expandEvent('SubstituteMade', { creatureName: 'CHANSEY', substituteHp: 90 }, CTX).steps))
      .toEqual(['CHANSEY made a SUBSTITUTE!']);
    expect(logLines(expandEvent('SubstituteFaded', { creatureName: 'CHANSEY' }, CTX).steps))
      .toEqual(["CHANSEY's SUBSTITUTE faded!"]);
  });
});

describe('expandEvent — DamageDealt', () => {
  it('immunity reads the Gen 1 line, with no hit sound and no damage number', () => {
    const { steps } = expandEvent('DamageDealt',
      { targetName: 'ARTICUNO', targetId: 2, damage: 0, typeEffectiveness: 0, hpAfter: 100, isCrit: false }, CTX);
    expect(logLines(steps)).toEqual(["It doesn't affect ARTICUNO!"]);
    expect(steps!.some(s => s.kind === 'emit')).toBe(false);          // no playHitSound
    expect(logLines(steps)[0]).not.toContain('damage');
  });

  it('appends crit + effectiveness suffixes in order', () => {
    const { steps } = expandEvent('DamageDealt',
      { targetName: 'ARTICUNO', targetId: 2, damage: 42, typeEffectiveness: 2, hpAfter: 58, isCrit: true, printsCritLine: true, printsEffectivenessLine: true, wording: 'Short' }, CTX);
    expect(logLines(steps)).toEqual(["ARTICUNO took 42 damage! Critical hit! It's super effective!"]);
  });

  it('uses "not very effective" for resisted hits', () => {
    const { steps } = expandEvent('DamageDealt',
      { targetName: 'ARTICUNO', targetId: 2, damage: 10, typeEffectiveness: 0.5, hpAfter: 90, isCrit: false, printsEffectivenessLine: true, wording: 'Short' }, CTX);
    expect(logLines(steps)).toEqual(["ARTICUNO took 10 damage! It's not very effective..."]);
  });

  it('prints no crit line for a repeated strike that was still a crit', () => {
    const { steps } = expandEvent('DamageDealt',
      { targetName: 'ARTICUNO', targetId: 2, damage: 42, typeEffectiveness: 1, hpAfter: 58, isCrit: true, printsCritLine: false, wording: 'Short' }, CTX);
    expect(logLines(steps)).toEqual(['ARTICUNO took 42 damage!']);
  });

  it('switches every hit line with the wording', () => {
    const { steps } = expandEvent('DamageDealt',
      { targetName: 'ARTICUNO', targetId: 2, damage: 42, typeEffectiveness: 2, hpAfter: 58, isCrit: true, printsCritLine: true, printsEffectivenessLine: true, wording: 'Long' }, CTX);
    expect(logLines(steps)).toEqual(["ARTICUNO took 42 damage! A critical hit! It's super-effective!"]);
    expect(logLines(expandEvent('SoakedHitReport', { printsCritLine: false, typeEffectiveness: 0.5, printsEffectivenessLine: true, wording: 'Long' }, CTX).steps))
      .toEqual(['It\'s not very effective…']);
    expect(logLines(expandEvent('SoakedHitReport', { printsOneHitKoLine: true, typeEffectiveness: 1, wording: 'Long' }, CTX).steps))
      .toEqual(["It's a one-hit KO!"]);
  });

  it('prints a soaked hit\'s crit and effectiveness as separate lines', () => {
    expect(logLines(expandEvent('SoakedHitReport', { printsCritLine: true, typeEffectiveness: 2, printsEffectivenessLine: true, wording: 'Short' }, CTX).steps))
      .toEqual(['Critical hit!', "It's super effective!"]);
    expect(logLines(expandEvent('SoakedHitReport', { printsCritLine: true, typeEffectiveness: 1, wording: 'Short' }, CTX).steps))
      .toEqual(['Critical hit!']);
  });

  it('prints "One-hit KO!" before the effectiveness line', () => {
    const { steps } = expandEvent('DamageDealt',
      { targetName: 'ONIX', targetId: 2, damage: 500, typeEffectiveness: 2, hpAfter: 0, isCrit: false, printsOneHitKoLine: true, printsEffectivenessLine: true, wording: 'Short' }, CTX);
    expect(logLines(steps)).toEqual(["ONIX took 500 damage! One-hit KO! It's super effective!"]);
    expect(logLines(expandEvent('SoakedHitReport', { printsOneHitKoLine: true, typeEffectiveness: 2, printsEffectivenessLine: true, wording: 'Short' }, CTX).steps))
      .toEqual(['One-hit KO!', "It's super effective!"]);
  });

  it('prints no effectiveness line when the flag is off', () => {
    const { steps } = expandEvent('DamageDealt',
      { targetName: 'ARTICUNO', targetId: 2, damage: 42, typeEffectiveness: 2, hpAfter: 58, isCrit: false, printsEffectivenessLine: false, wording: 'Short' }, CTX);
    expect(logLines(steps)).toEqual(['ARTICUNO took 42 damage!']);
    expect(logLines(expandEvent('SoakedHitReport', { printsCritLine: true, typeEffectiveness: 2, printsEffectivenessLine: false, wording: 'Short' }, CTX).steps))
      .toEqual(['Critical hit!']);
  });

  it('tags damage lines with a colour tone by effectiveness (super/weak/immune, none for neutral)', () => {
    const at = (eff: number) => logTones(expandEvent('DamageDealt',
      { targetName: 'ARTICUNO', targetId: 2, damage: 10, typeEffectiveness: eff, hpAfter: 90, isCrit: false }, CTX).steps);
    expect(at(2)).toEqual(['super']);
    expect(at(0.5)).toEqual(['weak']);
    expect(at(0)).toEqual(['immune']);
    expect(at(1)).toEqual([undefined]); // neutral hit — default line colour
  });

  it('Dev Mode: prints the low–high range in brackets right behind the actual damage, before the suffixes', () => {
    const { steps } = expandEvent('DamageDealt',
      { targetName: 'ARTICUNO', targetId: 2, damage: 37, typeEffectiveness: 2, hpAfter: 58, isCrit: false, minDamage: 32, maxDamage: 38, printsEffectivenessLine: true, wording: 'Short' }, CTX);
    expect(logLines(steps)).toEqual(["ARTICUNO took 37 damage (32–38)! It's super effective!"]);
  });

  it('prints no range when the server withheld it (dev off)', () => {
    const { steps } = expandEvent('DamageDealt',
      { targetName: 'ARTICUNO', targetId: 2, damage: 37, typeEffectiveness: 1, hpAfter: 58, isCrit: false, minDamage: null, maxDamage: null }, CTX);
    expect(logLines(steps)).toEqual(['ARTICUNO took 37 damage!']);
  });

  it('emits the hit sound + damage shake and updates HP before the log line', () => {
    const { steps } = expandEvent('DamageDealt',
      { targetName: 'ARTICUNO', targetId: 2, damage: 20, typeEffectiveness: 1, hpAfter: 80, isCrit: false }, CTX);
    expect(kinds(steps)).toEqual(['emit', 'emit', 'dispatch', 'wait', 'dispatch', 'wait']);
  });

  it('shakes the struck sprite (enemy side here), and not on an immune no-hit', () => {
    const hit = expandEvent('DamageDealt',
      { targetName: 'ARTICUNO', targetId: 2, damage: 20, typeEffectiveness: 1, hpAfter: 80, isCrit: false }, CTX);
    expect(emits(hit.steps)).toContainEqual({ type: 'playDamageShake', side: 'enemy' });

    const immune = expandEvent('DamageDealt',
      { targetName: 'ARTICUNO', targetId: 2, damage: 0, typeEffectiveness: 0, hpAfter: 100, isCrit: false }, CTX);
    expect(emits(immune.steps).some(c => c.type === 'playDamageShake')).toBe(false);
  });
});

describe('expandEvent — two-turn charge lines', () => {
  it('uses move-specific Gen 1 charge text', () => {
    expect(logLines(expandEvent('ChargingUp', { creatureName: 'MEWTWO', creatureId: 1, moveName: 'dig', outOfReach: 'Underground' }, CTX).steps))
      .toEqual(['MEWTWO dug a hole!']);
    expect(logLines(expandEvent('ChargingUp', { creatureName: 'MEWTWO', creatureId: 1, moveName: 'solar-beam', outOfReach: 'None' }, CTX).steps))
      .toEqual(['MEWTWO took in sunlight!']);
  });
});

describe('expandEvent — a Fly or Dig user leaves the field and returns', () => {
  const returns = (steps: Step[] = []) => emits(steps).filter(c => c.type === 'returnToField');

  it.each([
    ['fly', 'Flying', 1, 'player'],
    ['dig', 'Underground', 2, 'enemy'],
  ])('%s takes its user off the field before the charge line', (moveName, outOfReach, creatureId, side) => {
    const { steps } = expandEvent('ChargingUp', { creatureName: 'MEW', creatureId, moveName, outOfReach }, CTX);
    expect(emits(steps)).toEqual([{ type: 'leaveField', side, to: outOfReach }]);
    expect(kinds(steps)).toEqual(['wait', 'emit', 'awaitAnim', 'dispatch']);
  });

  it('a charge that stays within reach leaves its user on the field', () => {
    const { steps } = expandEvent('ChargingUp', { creatureName: 'MEW', creatureId: 1, moveName: 'fly', outOfReach: 'None' }, CTX);
    expect(emits(steps)).toEqual([]);
    expect(kinds(steps)).not.toContain('awaitAnim');
  });

  it('a used move brings its user back before the lunge', () => {
    const { steps } = expandEvent('MoveUsed', { attackerName: 'MEW', attackerId: 2, moveName: 'fly' }, CTX);
    expect(emits(steps).map(c => c.type)).toEqual(['returnToField', 'playMoveAnimation']);
    expect(returns(steps)).toEqual([{ type: 'returnToField', side: 'enemy' }]);
  });

  it.each([
    ['full paralysis', 'ActionBlocked', { reason: 'Paralysis' }],
    ['a confusion self-hit', 'ConfusionDamage', { damage: 5, hpAfter: 20 }],
  ])('a turn lost to %s brings the user back', (_, eventType, extra) => {
    const { steps } = expandEvent(eventType, { creatureName: 'MEW', creatureId: 2, ...extra }, CTX);
    expect(returns(steps)).toEqual([{ type: 'returnToField', side: 'enemy' }]);
  });

  it.each([
    ['"is disabled!"', 'MoveIsDisabled', { moveName: 'fly' }],
    ['sleep', 'ActionBlocked', { reason: 'Sleep' }],
    ['freeze', 'ActionBlocked', { reason: 'Freeze' }],
  ])('a turn lost to %s leaves the user off the field', (_, eventType, extra) => {
    const { steps } = expandEvent(eventType, { creatureName: 'MEW', creatureId: 2, ...extra }, CTX);
    expect(returns(steps)).toEqual([]);
  });
});

describe('expandEvent — stat stages', () => {
  it('says "sharply" for a two-stage change', () => {
    expect(logLines(expandEvent('StatStageChanged', { creatureName: 'MEWTWO', stat: 'Attack', delta: 2 }, CTX).steps))
      .toEqual(["MEWTWO's Attack sharply rose!"]);
  });
  it('plain "fell" for a single-stage drop', () => {
    expect(logLines(expandEvent('StatStageChanged', { creatureName: 'ARTICUNO', stat: 'Defense', delta: -1 }, CTX).steps))
      .toEqual(["ARTICUNO's Defense fell!"]);
  });

  it.each([
    ['a rise on the player', 1, 1, 'player', 'up', 1],
    ['a sharp rise on the foe', 2, 2, 'enemy', 'up', 2],
    ['a fall on the foe', 2, -1, 'enemy', 'down', 1],
    ['a sharp fall on the player', 1, -2, 'player', 'down', 2],
  ])('%s plays one arrow command and waits it out before the line', (_, creatureId, delta, side, direction, count) => {
    const { steps } = expandEvent('StatStageChanged', { creatureName: 'MEW', creatureId, stat: 'Attack', delta }, CTX);
    expect(emits(steps)).toEqual([{ type: 'playStatArrow', side, direction, count }]);
    const arrow = steps!.findIndex(s => s.kind === 'emit');
    expect(steps![arrow + 1]).toEqual({ kind: 'wait', ms: STAT_ARROW_MS });
    expect(steps![arrow + 2]).toMatchObject({ kind: 'dispatch', action: { type: 'LOG' } });
  });

  it.each([
    ['Haze', 'HazeClearedStages', { line: 'StatusChangesEliminated' }],
    ['a stat at its limit', 'ButNothingHappened', {}],
    ['a drop Mist stops in Gen 1', 'MoveFailed', {}],
    ['a drop Mist stops by name', 'StatDropBlocked', {}],
  ])('%s plays no arrow', (_, eventType, payload) => {
    const { steps } = expandEvent(eventType, { creatureName: 'MEW', creatureId: 2, ...payload }, CTX);
    expect(logLines(steps)).toHaveLength(1);
    expect(emits(steps).filter(c => c.type === 'playStatArrow')).toEqual([]);
  });
});

describe('expandEvent — control plane vs timeline', () => {
  it('the first BattleStarted is queued (not immediate) with the VS log — the scene plays its own entry', () => {
    const { now, steps } = expandEvent('BattleStarted',
      { playerName: 'MEWTWO', playerId: 1, enemyName: 'ARTICUNO', enemyId: 2, enemySpeciesId: 144, enemyLevel: 50 },
      { playerId: 1, encounterIndex: 1 });
    // Queued so it never jumps ahead of a draining animation queue; no spawnEnemy on the first encounter.
    expect(now).toBeUndefined();
    const dispatched = (steps ?? [])
      .filter((s): s is Extract<Step, { kind: 'dispatch' }> => s.kind === 'dispatch')
      .map(s => s.action.type);
    expect(dispatched).toEqual(['BATTLE_STARTED', 'LOG']);
    expect((steps ?? []).some(s => s.kind === 'emit')).toBe(false);
  });

  it('only the first BattleStarted holds the queue until the scene signals its entry is complete', () => {
    const payload = { playerName: 'MEWTWO', playerId: 1, enemyName: 'ARTICUNO', enemyId: 2, enemySpeciesId: 144, enemyLevel: 50 };
    const first = expandEvent('BattleStarted', payload, { playerId: 1, encounterIndex: 1 }).steps ?? [];
    const chained = expandEvent('BattleStarted', payload, { playerId: 1, encounterIndex: 2 }).steps ?? [];
    expect(first.at(-1)).toEqual({ kind: 'awaitEntry' });
    expect(chained.some(s => s.kind === 'awaitEntry')).toBe(false);
  });

  it('a chained BattleStarted (2nd+ encounter) announces the new challenger and emits a spawnEnemy command', () => {
    const { now, steps } = expandEvent('BattleStarted',
      { playerName: 'MEWTWO', playerId: 1, enemyName: 'ARBOK', enemyId: 2, enemySpeciesId: 24, enemyLevel: 52 },
      { playerId: 1, encounterIndex: 2 });
    expect(now).toBeUndefined();
    // The challenger line lives HERE now (not on the previous BattleEnded), so it can't precede an
    // unresolved between-battle instance like the Poké Center recovery. It comes before the VS line.
    expect(logLines(steps)).toEqual(['A new challenger approaches!', 'MEWTWO VS ARBOK']);
    const spawn = (steps ?? []).find(
      (s): s is Extract<Step, { kind: 'emit' }> => s.kind === 'emit' && s.command.type === 'spawnEnemy');
    expect(spawn).toBeDefined();
    expect((spawn!.command as { enemySpeciesId: number }).enemySpeciesId).toBe(24);
  });

  it('TurnStarted flows through the timeline (queued), not immediately — so HP syncs after damage animates', () => {
    const { now, steps } = expandEvent('TurnStarted',
      { turnNumber: 2, playerHp: 100, playerMaxHp: 150, playerStatus: 'None', enemyHp: 80, enemyMaxHp: 120, enemyStatus: 'None', moves: [], canSwitch: true }, CTX);
    expect(now).toBeUndefined();
    expect(steps).toHaveLength(1);
    expect(steps![0]).toMatchObject({ kind: 'dispatch', action: { type: 'TURN_STARTED', enemyHp: 80, canSwitch: true } });
  });

  it('TurnStarted defaults canSwitch to false when the field is absent (pre-Stage-C / non-party battle)', () => {
    const { steps } = expandEvent('TurnStarted',
      { turnNumber: 1, playerHp: 100, playerMaxHp: 150, playerStatus: 'None', enemyHp: 80, enemyMaxHp: 120, enemyStatus: 'None', moves: [] }, CTX);
    expect(steps![0]).toMatchObject({ kind: 'dispatch', action: { type: 'TURN_STARTED', canSwitch: false } });
  });

  it('TurnStarted carries fightContinuesLock, and defaults it to false when absent', () => {
    const base = { turnNumber: 1, playerHp: 100, playerMaxHp: 150, playerStatus: 'None', enemyHp: 80, enemyMaxHp: 120, enemyStatus: 'None', moves: [] };
    const locked = expandEvent('TurnStarted', { ...base, fightContinuesLock: true }, CTX).steps!;
    const absent = expandEvent('TurnStarted', base, CTX).steps!;
    expect(locked[0]).toMatchObject({ kind: 'dispatch', action: { type: 'TURN_STARTED', fightContinuesLock: true } });
    expect(absent[0]).toMatchObject({ kind: 'dispatch', action: { type: 'TURN_STARTED', fightContinuesLock: false } });
  });

  it('BattleEnded with the player winning is a silent intermission beat that reverts the player sprite', () => {
    // Endless chain: a player win is not the end — the next BattleStarted resumes play. It logs NOTHING here
    // (so a between-battle instance like the Poké Center recovery is never preceded by "a new challenger"),
    // but it does revert the player sprite in case it Transformed this battle.
    const { now, steps } = expandEvent('BattleEnded', { winnerName: 'MEWTWO', winnerId: 1 }, CTX);
    expect(now).toBeUndefined();
    expect(logLines(steps)).toEqual([]);
    expect(emits(steps)).toContainEqual({ type: 'resetPlayerSprite' });
  });

  it('BattleEnded with the player losing does nothing (RunEnded drives the game over)', () => {
    expect(expandEvent('BattleEnded', { winnerName: 'GENGAR', winnerId: 2 }, CTX)).toEqual({});
  });

  it('CreatureCaught takes the foe off the field and narrates the catch', () => {
    const { now, steps } = expandEvent('CreatureCaught', { name: 'PIDGEY', id: 2 }, CTX);
    expect(now).toBeUndefined();
    expect(emits(steps)).toEqual([{ type: 'leaveField', side: 'enemy', to: 'Flying' }]);
    expect(logLines(steps)).toEqual(['PIDGEY was caught!']);
  });

  it('CreatureFled resets the player sprite, since a flee skips BattleEnded', () => {
    const { now, steps } = expandEvent('CreatureFled', { name: 'PIDGEY', isPlayer: false, moveName: 'roar' }, CTX);
    expect(now).toBeUndefined();
    expect(emits(steps)).toContainEqual({ type: 'resetPlayerSprite' });
  });

  it.each([
    ['teleport', 'ABRA', true, 'ABRA ran from battle!'],
    ['teleport', 'ABRA', false, 'ABRA ran from battle!'],
    ['roar', 'PIDGEY', false, 'PIDGEY ran away scared!'],
    ['whirlwind', 'MEWTWO', true, 'MEWTWO was blown away!'],
  ])('CreatureFled from %s words the line by the move, as pokered does', (moveName, name, isPlayer, line) => {
    const { steps } = expandEvent('CreatureFled', { name, isPlayer, moveName }, CTX);
    expect(logLines(steps)).toEqual([line]);
  });

  it('RunEnded logs the run summary and queues the game-over phase flip', () => {
    const { now, steps } = expandEvent(
      'RunEnded', { battlesWon: 3, finalLevel: 52, finalCreatureName: 'MEWTWO' }, CTX);
    expect(now).toBeUndefined();
    expect(logLines(steps)).toEqual(['MEWTWO fainted! Run over — 3 wins, reached level 52.']);
    const dispatched = (steps ?? [])
      .filter((s): s is Extract<Step, { kind: 'dispatch' }> => s.kind === 'dispatch')
      .map(s => s.action.type);
    expect(dispatched).toContain('RUN_ENDED');
  });

  it('RunEnded uses the singular "win" for a single victory', () => {
    const { steps } = expandEvent(
      'RunEnded', { battlesWon: 1, finalLevel: 6, finalCreatureName: 'PIDGEY' }, CTX);
    expect(logLines(steps)).toEqual(['PIDGEY fainted! Run over — 1 win, reached level 6.']);
  });

  it('RecoveryOffered announces the Poké Center and raises the heal modal (queued, blocking)', () => {
    const { now, steps } = expandEvent(
      'RecoveryOffered', { creatureName: 'MEWTWO', speciesId: 150, battlesWon: 3 }, CTX);
    expect(now).toBeUndefined();
    expect(logLines(steps)).toEqual(['MEWTWO reached a Poké Center!']);
    const show = (steps ?? []).find(
      (s): s is Extract<Step, { kind: 'dispatch' }> => s.kind === 'dispatch' && s.action.type === 'SHOW_RECOVERY');
    expect(show).toBeDefined();
    const action = show!.action as Extract<Action, { type: 'SHOW_RECOVERY' }>;
    expect(action.speciesId).toBe(150);
    expect(action.battlesWon).toBe(3);
  });

  it('PlayerRecovered logs the Poké Center heal, refills HP to full, and clears the status badge', () => {
    const { now, steps } = expandEvent(
      'PlayerRecovered', { creatureName: 'MEWTWO', creatureId: 1, hpAfter: 150 }, CTX);
    expect(now).toBeUndefined();
    expect(logLines(steps)).toEqual(['MEWTWO was fully healed!']);
    const dispatched = (steps ?? [])
      .filter((s): s is Extract<Step, { kind: 'dispatch' }> => s.kind === 'dispatch')
      .map(s => s.action);
    expect(dispatched).toContainEqual({ type: 'UPDATE_HP', id: 1, hp: 150 });
    expect(dispatched).toContainEqual({ type: 'CLEAR_STATUS', id: 1 });
  });

  it('RecoveryDeclined logs the keep-going line', () => {
    const { steps } = expandEvent('RecoveryDeclined', { creatureName: 'MEWTWO' }, CTX);
    expect(logLines(steps)).toEqual(['MEWTWO decided to keep going!']);
  });

  it('BiomeChoiceOffered raises the map modal with the offered biomes (queued, blocking)', () => {
    const { now, steps } = expandEvent('BiomeChoiceOffered', {
      options: [
        { id: 'phantom-marsh', name: 'Phantom Marsh', types: ['Ghost', 'Poison'] },
        { id: 'tranquil-lake', name: 'Tranquil Lake', types: ['Water', 'Psychic'] },
      ],
    }, CTX);
    expect(now).toBeUndefined(); // queued through the timeline, not dispatched immediately
    const show = (steps ?? []).find(
      (s): s is Extract<Step, { kind: 'dispatch' }> =>
        s.kind === 'dispatch' && s.action.type === 'SHOW_BIOME_CHOICE');
    expect(show).toBeDefined();
    const action = show!.action as Extract<Action, { type: 'SHOW_BIOME_CHOICE' }>;
    expect(action.options.map(o => o.id)).toEqual(['phantom-marsh', 'tranquil-lake']);
    expect(action.options[0].types).toEqual(['Ghost', 'Poison']);
  });

  it('BiomeChoiceOffered tolerates a missing options list', () => {
    const { steps } = expandEvent('BiomeChoiceOffered', {}, CTX);
    const show = (steps ?? []).find(
      (s): s is Extract<Step, { kind: 'dispatch' }> =>
        s.kind === 'dispatch' && s.action.type === 'SHOW_BIOME_CHOICE');
    expect((show!.action as Extract<Action, { type: 'SHOW_BIOME_CHOICE' }>).options).toEqual([]);
  });

  it('BiomeEntered titles the next leg of the route and traces it on the map (by id + name)', () => {
    const { steps } = expandEvent('BiomeEntered', {
      biomeId: 'phantom-marsh', biomeName: 'Phantom Marsh', types: ['Ghost', 'Poison'],
    }, CTX);
    expect(logLines(steps)).toEqual(['Entered Phantom Marsh!']);
    expect(dispatched(steps)).toContainEqual({ type: 'MAP_BIOME_ENTERED', biomeId: 'phantom-marsh', biomeName: 'Phantom Marsh' });
  });

  it.each([
    ['EliteBattle', 'An Elite trainer blocks the path!'],
    ['BossBattle',  'The biome boss looms ahead!'],
    ['Shop',        'You happened upon a shop.'],
    ['Treasure',    'You found a treasure cache!'],
    ['Mystery',     'Something mysterious stirs…'],
  ])('RunNodeEntered banners the %s node in the event tone and advances the map pin', (kind, message) => {
    const { steps } = expandEvent('RunNodeEntered', { kind }, CTX);
    expect(logLines(steps)).toEqual([message]);
    // Nonstandard encounters (Elite/Boss) and non-battle nodes get the special-event colour.
    expect(logTones(steps)).toEqual(['event']);
    // …and every node advances the encounter-map pin one step.
    expect(dispatched(steps)).toContainEqual({ type: 'MAP_NODE_ENTERED' });
  });

  it('a WildBattle node advances the map pin but shows no banner (reads as a plain wild encounter)', () => {
    const { steps } = expandEvent('RunNodeEntered', { kind: 'WildBattle' }, CTX);
    expect(dispatched(steps)).toEqual([{ type: 'MAP_NODE_ENTERED' }]);
    expect(logLines(steps)).toEqual([]);
  });

  it('a Boss node names its trainer in the banner, titled by the picked biome, when one is known', () => {
    const { steps } = expandEvent('RunNodeEntered', { kind: 'BossBattle' },
      { playerId: 1, boss: { name: 'Brook', trainerClass: 'swimmer', isLeader: false }, biomeName: 'Cerulean Cove' });
    expect(logLines(steps)).toEqual(['Cerulean Cove boss Trainer Brook looms ahead!']);
  });

  describe('the trainer intro', () => {
    const TRAINER = {
      title: 'Trainer Brook', picture: { src: '/brook.png' },
      wantsToFight: 'Trainer Brook wants to fight!', sentOut: 'Trainer Brook sent out {POKEMON}!',
      defeated: '{PLAYER} defeated Trainer Brook!',
    };
    const start = (ctx: Partial<ExpandContext>) => expandEvent('BattleStarted',
      { playerName: 'BULBASAUR', playerId: 1, enemyName: 'ONIX', enemyId: 2, enemySpeciesId: 95, enemyLevel: 30 },
      { playerId: 1, encounterIndex: 2, ...ctx }).steps ?? [];
    const beats = (steps: Step[]) => steps.map(s =>
      s.kind === 'dispatch' ? (s.action.type === 'LOG' ? s.action.message : s.action.type)
        : s.kind === 'emit' ? s.command.type : s.kind);

    it('shows the trainer, sends them off, then brings in the Pokémon', () => {
      expect(beats(start({ trainer: TRAINER }))).toEqual([
        'BATTLE_STARTED', 'TRAINER_ENTERED', 'Trainer Brook wants to fight!', 'showTrainer', 'waitOrSkip',
        'dismissTrainer', 'wait', 'TRAINER_LEFT', 'Trainer Brook sent out ONIX!',
        "BULBASAUR VS Trainer Brook's ONIX", 'spawnEnemy', 'wait', 'waitOrSkip', 'TRAINER_LINE_CLOSED',
      ]);
    });

    it('puts the log\'s two lines in the box beside the trainer', () => {
      const lines = dispatched(start({ trainer: TRAINER })).flatMap(a => ('line' in a ? [a.line] : []));
      expect(lines).toEqual(['Trainer Brook wants to fight!', 'Trainer Brook sent out ONIX!']);
    });

    it('is absent from a wild fight', () => {
      expect(beats(start({ trainer: null }))).toEqual([
        'BATTLE_STARTED', 'A new challenger approaches!', 'BULBASAUR VS ONIX', 'spawnEnemy', 'wait',
      ]);
    });

    it('does not replay when a refresh re-enters the fight', () => {
      expect(beats(start({ trainer: TRAINER, encounterIndex: 1 }))).toEqual([
        'BATTLE_STARTED', "BULBASAUR VS Trainer Brook's ONIX", 'awaitEntry',
      ]);
    });

    it.each([
      ['a key press', () => Object.assign(new Event('keydown'), { repeat: false }), 0],
      ['a click', () => new Event('pointerdown'), 0],
      ['a held key, which is no new press', () => Object.assign(new Event('keydown'), { repeat: true }), 1500],
    ])('ends on %s', async (_, press, ms) => {
      vi.useFakeTimers();
      const view = new EventTarget();
      vi.stubGlobal('window', view);
      try {
        const seen: string[] = [];
        createTimelineRunner(a => seen.push(a.type)).enqueue([{ kind: 'waitOrSkip', ms: 1500 }]);
        view.dispatchEvent(press());
        if (ms > 0) {
          await vi.advanceTimersByTimeAsync(ms - 1);
          expect(seen).not.toContain('ANIMATING_DONE');
        }
        await vi.advanceTimersByTimeAsync(ms > 0 ? 1 : 0);
        expect(seen).toContain('ANIMATING_DONE');
      } finally {
        vi.unstubAllGlobals();
        vi.useRealTimers();
      }
    });
  });

  it('BiomeNodePlanRevealed feeds the ladder its seeded node plan (no battle-log line)', () => {
    const { steps } = expandEvent(
      'BiomeNodePlanRevealed', { nodeKinds: ['WildBattle', 'Shop', 'BossBattle'], boss: null }, CTX);
    expect(dispatched(steps)).toEqual([
      { type: 'MAP_PLAN_REVEALED', nodeKinds: ['WildBattle', 'Shop', 'BossBattle'], boss: null },
    ]);
    expect(logLines(steps)).toEqual([]);
  });

  it('RunPresentationRevealed is control-plane: generation + roster dispatch immediately, not as steps', () => {
    const { now, steps } = expandEvent(
      'RunPresentationRevealed', { generation: 'One', typeRoster: ['Normal', 'Fire'] }, CTX);
    // `now`, not steps — the theme must apply at once on a reconnect, never queue behind a mid-flight animation.
    expect(now).toEqual([
      { type: 'RUN_PRESENTATION', generation: 'One', typeRoster: ['Normal', 'Fire'] },
    ]);
    expect(steps).toBeUndefined();
  });

  it('RegionMapRevealed feeds the Town Map overlay the grid canvas, biome graph, and route paths', () => {
    const { steps } = expandEvent('RegionMapRevealed', {
      width: 8,
      height: 6,
      biomes: [
        { id: 'a', name: 'Alpha', types: ['Fire'], neighbours: ['b'], x: 1, y: 2 },
        { id: 'b', name: 'Beta', types: ['Water'], neighbours: ['a'], x: 3, y: 4 },
      ],
      routes: [
        { fromBiomeId: 'a', toBiomeId: 'b', cells: [{ x: 1, y: 2 }, { x: 2, y: 2 }, { x: 3, y: 2 }, { x: 3, y: 4 }] },
      ],
    }, CTX);
    expect(dispatched(steps)).toEqual([
      {
        type: 'REGION_MAP_REVEALED',
        width: 8,
        height: 6,
        biomes: [
          { id: 'a', name: 'Alpha', types: ['Fire'], neighbours: ['b'], x: 1, y: 2 },
          { id: 'b', name: 'Beta', types: ['Water'], neighbours: ['a'], x: 3, y: 4 },
        ],
        routes: [
          { fromBiomeId: 'a', toBiomeId: 'b', cells: [{ x: 1, y: 2 }, { x: 2, y: 2 }, { x: 3, y: 2 }, { x: 3, y: 4 }] },
        ],
        landName: null,
      },
    ]);
    expect(logLines(steps)).toEqual([]);
  });

  it('RegionMapRevealed carries a course\'s land and its Leader', () => {
    const { steps } = expandEvent('RegionMapRevealed', {
      width: 3, height: 3, routes: [], landName: 'Pallet Town to Pewter City',
      biomes: [{ id: 'gym', name: 'Pewter Gym', types: ['Rock'], neighbours: [], x: 1, y: 1, leaderName: 'Brock' }],
    }, CTX);
    expect(dispatched(steps)).toMatchObject([
      { landName: 'Pallet Town to Pewter City', biomes: [{ id: 'gym', leaderName: 'Brock' }] },
    ]);
  });

  it('names the Leader in the last stop\'s banner', () => {
    const ctx = { playerId: 1, boss: { name: 'Brock', trainerClass: 'leader', isLeader: true }, biomeName: 'Pewter Gym' };
    expect(logLines(expandEvent('RunNodeEntered', { kind: 'BossBattle' }, ctx).steps))
      .toEqual(['Leader Brock awaits you in Pewter Gym!']);
  });

  it('RunEnded with a beaten boss is a win', () => {
    const { steps } = expandEvent('RunEnded', {
      battlesWon: 9, finalLevel: 15, finalCreatureName: 'SQUIRTLE', finalCreatureId: 1, beatenBoss: 'Brock',
    }, CTX);
    expect(logLines(steps)).toEqual(['You beat Brock! Run over — 9 wins, reached level 15.']);
    expect(dispatched(steps)).toContainEqual({ type: 'RUN_ENDED', battlesWon: 9, finalLevel: 15, beatenBoss: 'Brock' });
  });

  it('RecoveryOffered puts the map pin on the synthesized Poké Center (Rest) cap, absolutely', () => {
    // Not a plan node (ENCOUNTER_DESIGN.md §5); absolute, since a reconnect replays it (RECONNECT_RESILIENCE R1d-d).
    const { steps } = expandEvent(
      'RecoveryOffered', { creatureName: 'MEWTWO', speciesId: 150, battlesWon: 3 }, CTX);
    expect(dispatched(steps)).toContainEqual({ type: 'MAP_PIN_TO_REST' });
    expect(dispatched(steps)).not.toContainEqual({ type: 'MAP_NODE_ENTERED' });
  });

  it('RunMapSnapshot is a queued step, so it lands after the replayed biome and plan', () => {
    const { now, steps } = expandEvent('RunMapSnapshot', {
      routePath: ['woods', 'marsh'], nodesEntered: 2, restReached: false, currentNodeKind: 'BossBattle',
    }, CTX);
    expect(now).toBeUndefined();
    expect(dispatched(steps)).toEqual([
      { type: 'MAP_SNAPSHOT', routePath: ['woods', 'marsh'], nodesEntered: 2, restReached: false },
    ]);
  });

  it('PrizeMoneyWon bumps the gold total and says who got it, in the generation\'s words', () => {
    const { steps } = expandEvent('PrizeMoneyWon', { amount: 40, goldTotal: 65 },
      { ...CTX, trainerName: 'RED', prizeMoney: presentationFor('One').trainers.prizeMoney });
    expect(logLines(steps)).toEqual(['RED got 40₽ for winning!']);
    expect(logTones(steps)).toEqual(['loot']);
    expect(dispatched(steps)).toContainEqual({ type: 'SET_GOLD', gold: 65 });
    expect(dispatched(steps).some(a => a.type === 'SHOW_DROP')).toBe(false);
  });

  it('CoinsPickedUp bumps the gold total and says who got it, in the generation\'s words', () => {
    const { steps } = expandEvent('CoinsPickedUp', { amount: 3, goldTotal: 68 },
      { ...CTX, trainerName: 'RED', coinsPickedUp: presentationFor('One').coinsPickedUp });
    expect(logLines(steps)).toEqual(['RED picked up 3₽!']);
    expect(logTones(steps)).toEqual(['loot']);
    expect(dispatched(steps)).toContainEqual({ type: 'SET_GOLD', gold: 68 });
  });

  it('RewardGranted (battle drop) bumps the gold total, logs a loot line, and raises the drop hover', () => {
    const { steps } = expandEvent('RewardGranted',
      { source: 'Battle', gold: 25, goldTotal: 25, itemNames: ['hyper-potion'] }, CTX);
    expect(logLines(steps)).toEqual(['Found 25₽, HYPER POTION!']);
    expect(logTones(steps)).toEqual(['loot']); // reward lines are yellow
    const actions = dispatched(steps);
    expect(actions).toContainEqual({ type: 'SET_GOLD', gold: 25 });
    expect(actions).toContainEqual({ type: 'SHOW_DROP', gold: 25, itemNames: ['hyper-potion'] });
  });

  it('RewardGranted (empty drop) still logs but raises no drop hover', () => {
    const { steps } = expandEvent('RewardGranted',
      { source: 'Battle', gold: 0, goldTotal: 12, itemNames: [] }, CTX);
    expect(logLines(steps)).toEqual(['Found nothing this time!']);
    const actions = dispatched(steps);
    expect(actions).toContainEqual({ type: 'SET_GOLD', gold: 12 });
    // Nothing actually dropped → no hover (it would be an empty popup).
    expect(actions.map(a => a.type)).not.toContain('SHOW_DROP');
  });

  it('RewardGranted (Treasure node) uses the SAME drop hover as a battle drop — no blocking modal', () => {
    const { steps } = expandEvent('RewardGranted',
      { source: 'Treasure', gold: 40, goldTotal: 65, itemNames: ['Full Restore'] }, CTX);
    expect(logLines(steps)).toEqual(['The treasure held 40₽, FULL RESTORE!']);
    expect(logTones(steps)).toEqual(['loot']);
    const actions = dispatched(steps);
    expect(actions).toContainEqual({ type: 'SET_GOLD', gold: 65 });
    // The generic vanishing hover — the same one a battle drop raises (the OK modal is gone).
    expect(actions).toContainEqual({ type: 'SHOW_DROP', gold: 40, itemNames: ['Full Restore'] });
    expect(actions.map(a => a.type)).not.toContain('SHOW_REWARD');
  });

  it('RewardChoiceOffered parses the options off the wire and raises the choice modal', () => {
    const { steps } = expandEvent('RewardChoiceOffered', {
      source: 'Battle',
      options: [
        { kind: 'item', itemId: 25, itemName: 'hyper-potion', rarity: 'Rare', gold: 0 },
        { kind: 'item', itemId: 42, itemName: 'antidote', rarity: 'Common', gold: 0 },
        { kind: 'gold', itemId: 0, itemName: null, rarity: null, gold: 60 },
      ],
    }, CTX);
    const actions = dispatched(steps);
    expect(actions).toContainEqual({
      type: 'SHOW_REWARD_CHOICE',
      source: 'Battle',
      options: [
        { kind: 'item', itemId: 25, itemName: 'hyper-potion', rarity: 'Rare', gold: 0, hpRestore: 0, cureStatus: false, restoreLowPp: false, label: null, moveName: null, power: 0, accuracy: 0, damageType: null, attackType: null, pp: 0, speciesId: 0, level: 0 },
        { kind: 'item', itemId: 42, itemName: 'antidote', rarity: 'Common', gold: 0, hpRestore: 0, cureStatus: false, restoreLowPp: false, label: null, moveName: null, power: 0, accuracy: 0, damageType: null, attackType: null, pp: 0, speciesId: 0, level: 0 },
        { kind: 'gold', itemId: 0, itemName: null, rarity: null, gold: 60, hpRestore: 0, cureStatus: false, restoreLowPp: false, label: null, moveName: null, power: 0, accuracy: 0, damageType: null, attackType: null, pp: 0, speciesId: 0, level: 0 },
      ],
    });
  });

  it('RewardChoiceOffered parses a Quick Heal option (kind "heal") with its restore fields off the wire', () => {
    const { steps } = expandEvent('RewardChoiceOffered', {
      source: 'Battle',
      options: [
        { kind: 'heal', itemId: 0, itemName: null, rarity: null, gold: 0, hpRestore: 24, cureStatus: true, restoreLowPp: false, label: 'Quick Heal' },
        { kind: 'gold', itemId: 0, itemName: null, rarity: null, gold: 60 },
      ],
    }, CTX);
    const actions = dispatched(steps);
    expect(actions).toContainEqual({
      type: 'SHOW_REWARD_CHOICE',
      source: 'Battle',
      options: [
        { kind: 'heal', itemId: 0, itemName: null, rarity: null, gold: 0, hpRestore: 24, cureStatus: true, restoreLowPp: false, label: 'Quick Heal', moveName: null, power: 0, accuracy: 0, damageType: null, attackType: null, pp: 0, speciesId: 0, level: 0 },
        { kind: 'gold', itemId: 0, itemName: null, rarity: null, gold: 60, hpRestore: 0, cureStatus: false, restoreLowPp: false, label: null, moveName: null, power: 0, accuracy: 0, damageType: null, attackType: null, pp: 0, speciesId: 0, level: 0 },
      ],
    });
  });

  it('RewardChoiceOffered parses a Pokémon option (kind "creature") with its species and level', () => {
    const { steps } = expandEvent('RewardChoiceOffered', {
      source: 'Battle', options: [{ kind: 'creature', label: 'ONIX', speciesId: 95, level: 14 }],
    }, CTX);
    expect(dispatched(steps)).toMatchObject([
      { type: 'SHOW_REWARD_CHOICE', options: [{ kind: 'creature', label: 'ONIX', speciesId: 95, level: 14 }] },
    ]);
  });

  it('RewardChoiceOffered parses a move-teach option (kind "moveTeach") with its move stats off the wire', () => {
    const { steps } = expandEvent('RewardChoiceOffered', {
      source: 'Battle',
      options: [
        { kind: 'moveTeach', itemId: 0, itemName: null, rarity: null, gold: 0, hpRestore: 0, cureStatus: false, restoreLowPp: false, label: null, moveName: 'hyper-beam', power: 150, accuracy: 90, damageType: 'Normal', attackType: 'Special', pp: 5, speciesId: 0, level: 0 },
        { kind: 'gold', itemId: 0, itemName: null, rarity: null, gold: 60 },
      ],
    }, CTX);
    const actions = dispatched(steps);
    expect(actions).toContainEqual({
      type: 'SHOW_REWARD_CHOICE',
      source: 'Battle',
      options: [
        { kind: 'moveTeach', itemId: 0, itemName: null, rarity: null, gold: 0, hpRestore: 0, cureStatus: false, restoreLowPp: false, label: null, moveName: 'hyper-beam', power: 150, accuracy: 90, damageType: 'Normal', attackType: 'Special', pp: 5, speciesId: 0, level: 0 },
        { kind: 'gold', itemId: 0, itemName: null, rarity: null, gold: 60, hpRestore: 0, cureStatus: false, restoreLowPp: false, label: null, moveName: null, power: 0, accuracy: 0, damageType: null, attackType: null, pp: 0, speciesId: 0, level: 0 },
      ],
    });
  });

  it('ShopOffered parses the stock off the wire and raises the shop modal with the balance', () => {
    const { now, steps } = expandEvent('ShopOffered', {
      balance: 142,
      items: [
        { itemId: 17, itemName: 'potion', price: 8, rarity: 'Common' },
        { itemId: 20, itemName: 'elixir', price: 90, rarity: 'Epic' },
      ],
    }, CTX);
    expect(now).toBeUndefined(); // queued through the timeline, not dispatched immediately
    const actions = dispatched(steps);
    expect(actions).toContainEqual({
      type: 'SHOW_SHOP',
      balance: 142,
      items: [
        { itemId: 17, itemName: 'potion', price: 8, rarity: 'Common' },
        { itemId: 20, itemName: 'elixir', price: 90, rarity: 'Epic' },
      ],
    });
  });

  it('ShopOffered tolerates a missing items list', () => {
    const { steps } = expandEvent('ShopOffered', { balance: 50 }, CTX);
    const actions = dispatched(steps);
    expect(actions).toContainEqual({ type: 'SHOW_SHOP', balance: 50, items: [] });
  });

  it('ShopItemPurchased updates the balance/gold and logs the buy — modal stays open (no HIDE_SHOP)', () => {
    const { steps } = expandEvent('ShopItemPurchased',
      { itemName: 'super-potion', price: 20, balance: 122 }, CTX);
    expect(logLines(steps)).toEqual(['Bought super-potion for 20₽!']);
    expect(logTones(steps)).toEqual(['loot']);
    const actions = dispatched(steps);
    expect(actions).toContainEqual({ type: 'SHOP_PURCHASED', itemName: 'super-potion', price: 20, balance: 122 });
    // The modal stays open across buys — closing is the player's Leave, not a purchase.
    expect(actions.map(a => a.type)).not.toContain('HIDE_SHOP');
  });

  it('RewardGranted (Mystery, nothing rolled) still bumps gold and logs, but raises no hover', () => {
    const { steps } = expandEvent('RewardGranted',
      { source: 'Mystery', gold: 0, goldTotal: 10, itemNames: [] }, CTX);
    expect(logLines(steps)).toEqual(['The mystery held nothing this time!']);
    const actions = dispatched(steps);
    expect(actions).toContainEqual({ type: 'SET_GOLD', gold: 10 });
    // An empty node reward: no hover (nothing to show), and no modal (it's gone).
    expect(actions.map(a => a.type)).not.toContain('SHOW_DROP');
    expect(actions.map(a => a.type)).not.toContain('SHOW_REWARD');
  });

  it('EvolutionOffered announces it and raises the Allow/Cancel modal (queued, blocking)', () => {
    const { steps } = expandEvent('EvolutionOffered', {
      fromName: 'MACHOKE', toName: 'MACHAMP', creatureId: 7, fromSpeciesId: 67, toSpeciesId: 68,
    }, CTX);
    expect(logLines(steps)).toEqual(['What? MACHOKE is evolving!']);
    const dispatched = (steps ?? [])
      .filter((s): s is Extract<Step, { kind: 'dispatch' }> => s.kind === 'dispatch')
      .map(s => s.action);
    expect(dispatched).toContainEqual({
      type: 'SHOW_EVOLUTION_PROMPT', fromName: 'MACHOKE', toName: 'MACHAMP', fromSpeciesId: 67, toSpeciesId: 68,
    });
  });

  it('EvolutionCancelled logs the stopped-evolving line', () => {
    const { steps } = expandEvent('EvolutionCancelled', { creatureName: 'MACHOKE' }, CTX);
    expect(logLines(steps)).toEqual(['MACHOKE stopped evolving.']);
  });

  it('CreatureEvolved plays the evolution screen and waits for it before the confirm line (no duplicate "evolving" line)', () => {
    const { steps } = expandEvent('CreatureEvolved', {
      fromName: 'CHARMANDER', toName: 'CHARMELEON', creatureId: 7, fromSpeciesId: 4, toSpeciesId: 5, toSpeciesName: 'CHARMELEON',
    }, { ...CTX, playerId: 7 });

    // The "is evolving!" line plays in the offer, not here — this arm only confirms.
    expect(logLines(steps)).toEqual(['CHARMANDER evolved into CHARMELEON!']);

    expect(emits(steps)).toEqual([{ type: 'evolvePlayerSprite', toSpeciesId: 5 }]);

    // The timeline awaits the screen BEFORE the "evolved into" confirm line lands on the new sprite.
    const animIdx = (steps ?? []).findIndex(s => s.kind === 'awaitEvolutionScreen');
    const confirmIdx = (steps ?? []).findIndex(
      s => s.kind === 'dispatch' && s.action.type === 'LOG'
        && s.action.message === 'CHARMANDER evolved into CHARMELEON!',
    );
    expect(animIdx).toBeGreaterThanOrEqual(0);
    expect(animIdx).toBeLessThan(confirmIdx);

    // The HUD is renamed only once the screen has played.
    const renameIdx = (steps ?? []).findIndex(
      s => s.kind === 'dispatch' && s.action.type === 'CREATURE_RENAMED',
    );
    expect(renameIdx).toBeGreaterThan(animIdx);
    const rename = dispatched(steps).find(
      (a): a is Extract<Action, { type: 'CREATURE_RENAMED' }> => a.type === 'CREATURE_RENAMED',
    );
    expect(rename?.id).toBe(7); // keyed by the creature's id, which is stable across the rename
    expect(rename?.toName).toBe('CHARMELEON');
  });

  // docs/TODO.md — Creature Naming: a nicknamed creature's ToName (kept as the nickname) and ToSpeciesName (the
  // evolved species) diverge — the log line must use the latter, or a nicknamed creature reads "SPROUT evolved
  // into SPROUT!". Found by `pr-review`, 2026-09-14.
  it('CreatureEvolved announces the species name, not a repeated nickname', () => {
    const { steps } = expandEvent('CreatureEvolved', {
      fromName: 'Sprout', toName: 'Sprout', creatureId: 7, fromSpeciesId: 1, toSpeciesId: 2, toSpeciesName: 'IVYSAUR',
    }, CTX);

    expect(logLines(steps)).toEqual(['Sprout evolved into IVYSAUR!']);

    // The HUD rename still carries the live nickname, not the species name.
    const rename = dispatched(steps).find(
      (a): a is Extract<Action, { type: 'CREATURE_RENAMED' }> => a.type === 'CREATURE_RENAMED',
    );
    expect(rename?.toName).toBe('Sprout');
  });

  it('LeveledUp announces the level and shows the stat-gain panel (no auto-hide)', () => {
    const { steps } = expandEvent('LeveledUp', {
      creatureName: 'MEWTWO', newLevel: 12, xpThisLevel: 40, xpToNextLevel: 100,
      stats: { maxHp: 130, attack: 78, defense: 65, special: 70, speed: 90 },
      statGains: { maxHp: 3, attack: 2, defense: 2, special: 1, speed: 2 },
    }, CTX);
    expect(logLines(steps)).toEqual(['MEWTWO grew to level 12!']);
    const dispatched = (steps ?? [])
      .filter((s): s is Extract<Step, { kind: 'dispatch' }> => s.kind === 'dispatch')
      .map(s => s.action.type);
    expect(dispatched).toContain('SHOW_LEVEL_UP');
    // The panel now persists until the player's next click — the timeline must NOT auto-hide it.
    expect(dispatched).not.toContain('HIDE_LEVEL_UP');

    const show = (steps ?? []).find(
      (s): s is Extract<Step, { kind: 'dispatch' }> => s.kind === 'dispatch' && s.action.type === 'SHOW_LEVEL_UP');
    const action = show!.action as Extract<Action, { type: 'SHOW_LEVEL_UP' }>;
    expect(action.level).toBe(12);
    expect(action.creatureName).toBe('MEWTWO');
    expect(action.gains).toEqual({ maxHp: 3, attack: 2, defense: 2, special: 1, speed: 2 });
    expect(action.totals.maxHp).toBe(130);
  });

  it('a bench Exp-Share level-up (onBench) shows the attributed panel but does NOT move the active nameplate', () => {
    const { steps } = expandEvent('LeveledUp', {
      creatureName: 'BLASTOISE', newLevel: 41, xpThisLevel: 20, xpToNextLevel: 120, onBench: true,
      stats: { maxHp: 150, attack: 95, defense: 110, special: 100, speed: 88 },
      statGains: { maxHp: 4, attack: 2, defense: 3, special: 2, speed: 1 },
    }, CTX);
    // Announced and shown, attributed to the bench member…
    expect(logLines(steps)).toEqual(['BLASTOISE grew to level 41!']);
    const show = (steps ?? []).find(
      (s): s is Extract<Step, { kind: 'dispatch' }> => s.kind === 'dispatch' && s.action.type === 'SHOW_LEVEL_UP');
    expect((show!.action as Extract<Action, { type: 'SHOW_LEVEL_UP' }>).creatureName).toBe('BLASTOISE');
    // …but the on-field creature's nameplate/XP bar must be left untouched: no LEVELED_UP, no XP_SET.
    const dispatched = (steps ?? [])
      .filter((s): s is Extract<Step, { kind: 'dispatch' }> => s.kind === 'dispatch')
      .map(s => s.action.type);
    expect(dispatched).not.toContain('LEVELED_UP');
    expect(dispatched).not.toContain('XP_SET');
  });
});

describe('expandEvent — level-up jingle', () => {
  const jingle: Jingle = [{ wave: 'square', notes: [{ ms: 1000, hz: 440 }, { ms: 2000 }] }];
  const levelUp = {
    creatureName: 'MEWTWO', newLevel: 12, xpThisLevel: 40, xpToNextLevel: 100,
    stats: { maxHp: 130, attack: 78, defense: 65, special: 70, speed: 90 },
    statGains: { maxHp: 3, attack: 2, defense: 2, special: 1, speed: 2 },
  };
  const expand = (event: string, payload: Record<string, unknown>) =>
    expandEvent(event, payload, { ...CTX, levelUpJingle: jingle }).steps ?? [];
  const sounds = (steps: Step[]) => steps.flatMap(s => s.kind === 'emit' ? [s.command] : []);
  const waited = (steps: Step[]) => steps.reduce((sum, s) => sum + (s.kind === 'wait' ? s.ms : 0), 0);

  it.each([
    ['an active level-up', 'LeveledUp', levelUp, 'playLevelUpSound'],
    ['a benched level-up', 'LeveledUp', { ...levelUp, onBench: true }, 'playLevelUpSound'],
    ['a learned move', 'MoveLearned', { creatureName: 'MEWTWO', moveName: 'swift' }, 'playMoveLearnedSound'],
  ])('%s plays the jingle right after its line and waits it out', (_, event, payload, type) => {
    const steps = expand(event, payload);
    const at = steps.findIndex(s => s.kind === 'emit');

    expect(sounds(steps)).toEqual([{ type, jingle }]);
    expect(steps[at - 1]).toMatchObject({ kind: 'dispatch', action: { type: 'LOG' } });
    expect(waited(steps.slice(at))).toBe(3000);
  });

  it('opens the stat panel as the jingle starts', () => {
    for (const onBench of [false, true]) {
      const steps = expand('LeveledUp', { ...levelUp, onBench });
      const at = steps.findIndex(s => s.kind === 'emit');
      expect(steps[at + 1]).toMatchObject({ kind: 'dispatch', action: { type: 'SHOW_LEVEL_UP' } });
    }
  });

  it.each([
    ['MoveLearnDeclined', { creatureName: 'MEWTWO', moveName: 'swift' }],
    ['MoveForgotten', { creatureName: 'MEWTWO', moveName: 'swift' }],
    ['MimicLearned', { creatureName: 'MEWTWO', creatureId: 1, moveName: 'swift' }],
  ])('%s is silent', (event, payload) => {
    const steps = expand(event, payload);
    expect(logLines(steps)).toHaveLength(1);
    expect(sounds(steps)).toEqual([]);
  });
});

describe('expandEvent — level-up move learning', () => {
  it('MoveLearned formats the learned move name', () => {
    expect(logLines(expandEvent('MoveLearned', { creatureName: 'CHARMANDER', moveName: 'ember' }, CTX).steps))
      .toEqual(['CHARMANDER learned EMBER!']);
  });

  it('MoveReplacementRequired announces the attempt and raises the replace-move modal', () => {
    const { now, steps } = expandEvent('MoveReplacementRequired',
      { creatureName: 'CHARMANDER', newMoveName: 'ember', currentMoves: ['tackle', 'growl', 'tail-whip', 'scratch'] }, CTX);
    expect(now).toBeUndefined();
    expect(logLines(steps)).toEqual([
      'CHARMANDER is trying to learn EMBER!',
      'But CHARMANDER already knows 4 moves.',
    ]);
    const show = (steps ?? []).find(
      (s): s is Extract<Step, { kind: 'dispatch' }> => s.kind === 'dispatch' && s.action.type === 'SHOW_MOVE_REPLACEMENT');
    expect(show).toBeDefined();
    const action = show!.action as Extract<Action, { type: 'SHOW_MOVE_REPLACEMENT' }>;
    expect(action.newMoveName).toBe('ember');
    expect(action.currentMoves).toEqual(['tackle', 'growl', 'tail-whip', 'scratch']);
  });

  it('MoveTeachTargetRequired raises the teach-target picker with the move stats and candidate ability list', () => {
    const { steps } = expandEvent('MoveTeachTargetRequired', {
      moveName: 'Hyper Beam',
      power: 150,
      accuracy: 90,
      damageType: 'Normal',
      attackType: 'Special',
      pp: 5,
      candidates: [
        { speciesId: 6, id: 11, name: 'CHARIZARD', level: 36, hp: 90, maxHp: 100, status: 'None', able: true },
        { speciesId: 1, id: 12, name: 'BULBASAUR', level: 20, hp: 60, maxHp: 60, status: 'None', able: false },
      ],
    }, CTX);
    const show = (steps ?? []).find(
      (s): s is Extract<Step, { kind: 'dispatch' }> => s.kind === 'dispatch' && s.action.type === 'SHOW_MOVE_TEACH_TARGET');
    expect(show).toBeDefined();
    const action = show!.action as Extract<Action, { type: 'SHOW_MOVE_TEACH_TARGET' }>;
    expect(action.moveName).toBe('Hyper Beam');
    expect(action.power).toBe(150);
    expect(action.candidates).toEqual([
      { speciesId: 6, id: 11, name: 'CHARIZARD', level: 36, hp: 90, maxHp: 100, status: 'None', able: true },
      { speciesId: 1, id: 12, name: 'BULBASAUR', level: 20, hp: 60, maxHp: 60, status: 'None', able: false },
    ]);
  });

  it('StoneTargetRequired raises the stone picker with each member flagged able or not', () => {
    const candidates = [
      { speciesId: 37, id: 11, name: 'VULPIX', level: 20, hp: 0, maxHp: 50, status: 'None', able: true },
      { speciesId: 1, id: 12, name: 'BULBASAUR', level: 20, hp: 60, maxHp: 60, status: 'None', able: false },
    ];
    const { steps } = expandEvent('StoneTargetRequired', { stoneName: 'fire-stone', candidates }, CTX);
    expect(dispatched(steps)).toEqual([{ type: 'SHOW_STONE_TARGET', stoneName: 'fire-stone', candidates }]);
  });

  it('EvolutionStarted announces the evolution and raises no Allow/Cancel prompt', () => {
    const { steps } = expandEvent('EvolutionStarted', { creatureName: 'VULPIX', creatureId: 11 }, CTX);
    expect(logLines(steps)).toEqual(['What? VULPIX is evolving!']);
    expect(dispatched(steps).map(a => a.type)).toEqual(['LOG']);
  });

  it('RewardChoiceOffered keeps a stone option\'s kind and name off the wire', () => {
    const { steps } = expandEvent('RewardChoiceOffered', {
      source: 'Battle', options: [{ kind: 'stone', itemId: 82, itemName: 'fire-stone' }],
    }, CTX);
    const show = dispatched(steps).find(a => a.type === 'SHOW_REWARD_CHOICE') as Extract<Action, { type: 'SHOW_REWARD_CHOICE' }>;
    expect(show.options[0]).toMatchObject({ kind: 'stone', itemId: 82, itemName: 'fire-stone' });
  });

  it('MoveForgotten and MoveLearnDeclined read the canonical Gen 1 lines', () => {
    expect(logLines(expandEvent('MoveForgotten', { creatureName: 'CHARMANDER', moveName: 'growl' }, CTX).steps))
      .toEqual(['CHARMANDER forgot GROWL!']);
    expect(logLines(expandEvent('MoveLearnDeclined', { creatureName: 'CHARMANDER', moveName: 'ember' }, CTX).steps))
      .toEqual(['CHARMANDER did not learn EMBER.']);
  });
});

describe('expandEvent — crash / flinch / multi-hit', () => {
  it('CrashDamage updates the user HP before logging the Gen 1 crash line', () => {
    const { steps } = expandEvent('CrashDamage', { sourceName: 'HITMONLEE', sourceId: 3, damage: 1, hpAfter: 119 }, CTX);
    expect(kinds(steps)).toEqual(['dispatch', 'wait', 'dispatch']);
    expect(steps![0]).toMatchObject({ kind: 'dispatch', action: { type: 'UPDATE_HP', id: 3, hp: 119 } });
    expect(logLines(steps)).toEqual(['HITMONLEE kept going and crashed!']);
  });

  it('FlinchBlocked logs the flinch line', () => {
    expect(logLines(expandEvent('FlinchBlocked', { creatureName: 'ARTICUNO' }, CTX).steps))
      .toEqual(["ARTICUNO flinched and couldn't move!"]);
  });

  it('MultiHitCompleted words the line per side and always says "times"', () => {
    expect(logLines(expandEvent('MultiHitCompleted', { hits: 2, line: 'HitTheEnemy' }, CTX).steps)).toEqual(['Hit the enemy 2 times!']);
    expect(logLines(expandEvent('MultiHitCompleted', { hits: 2, line: 'Hit' }, CTX).steps)).toEqual(['Hit 2 times!']);
    expect(logLines(expandEvent('MultiHitCompleted', { hits: 1, line: 'Hit' }, CTX).steps)).toEqual(['Hit 1 times!']);
  });
});

describe('expandEvent — Disable', () => {
  it('MoveDisabled formats the locked move name', () => {
    expect(logLines(expandEvent('MoveDisabled', { targetName: 'ARTICUNO', moveName: 'ice-beam' }, CTX).steps))
      .toEqual(["ARTICUNO's ICE BEAM was disabled!"]);
  });
  it('MoveIsDisabled names the move that could not be used', () => {
    expect(logLines(expandEvent('MoveIsDisabled', { creatureName: 'ARTICUNO', moveName: 'ice-beam' }, CTX).steps))
      .toEqual(["ARTICUNO's ICE BEAM is disabled!"]);
  });
  it('MoveReEnabled announces the move is usable again', () => {
    expect(logLines(expandEvent('MoveReEnabled', { creatureName: 'ARTICUNO', moveName: 'ice-beam' }, CTX).steps))
      .toEqual(["ARTICUNO's ICE BEAM is no longer disabled!"]);
  });
});

describe('expandEvent — Mist', () => {
  it('MistApplied plays the status sound and logs the line', () => {
    const { steps } = expandEvent('MistApplied', { creatureName: 'ARTICUNO' }, CTX);
    expect(steps!.some(s => s.kind === 'emit')).toBe(true);   // playStatusSound
    expect(logLines(steps)).toEqual(['ARTICUNO became shrouded in mist!']);
  });
  it('StatDropBlocked logs the Mist protection line', () => {
    expect(logLines(expandEvent('StatDropBlocked', { creatureName: 'ARTICUNO' }, CTX).steps))
      .toEqual(['ARTICUNO is protected by the mist!']);
  });
});

describe('expandEvent — Heal & Mimic', () => {
  it('Healed updates HP before the regained-health line', () => {
    const { steps } = expandEvent('Healed', { creatureName: 'CHANSEY', creatureId: 4, healAmount: 100, hpAfter: 150 }, CTX);
    expect(steps![0]).toMatchObject({ kind: 'dispatch', action: { type: 'UPDATE_HP', id: 4, hp: 150 } });
    expect(logLines(steps)).toEqual(['CHANSEY regained health!']);
  });
  it('MimicLearned formats the copied move name', () => {
    expect(logLines(expandEvent('MimicLearned', { creatureName: 'DITTO', moveName: 'ice-beam' }, CTX).steps))
      .toEqual(['DITTO learned ICE BEAM!']);
  });
  it('TransformedInto names both creatures and morphs the transforming side to the copied species', () => {
    // DITTO is the enemy here (player is MEWTWO) → the enemy front sprite morphs to species 25 (Pikachu).
    const { steps } = expandEvent('TransformedInto',
      { creatureName: 'DITTO', creatureId: 2, targetName: 'PIKACHU', targetId: 5, intoSpeciesId: 25 }, CTX);
    expect(logLines(steps)).toEqual(['DITTO transformed into PIKACHU!']);
    expect(emits(steps)).toContainEqual({ type: 'transformSprite', side: 'enemy', speciesId: 25 });
  });
  it('TransformedInto morphs the player back sprite when the player transforms', () => {
    const { steps } = expandEvent('TransformedInto',
      { creatureName: 'MEWTWO', creatureId: 1, targetName: 'DITTO', targetId: 2, intoSpeciesId: 132 }, CTX);
    expect(emits(steps)).toContainEqual({ type: 'transformSprite', side: 'player', speciesId: 132 });
  });
  it('ConvertedType names the target under the ConvertedToTargetsType line', () => {
    const payload = { creatureName: 'PORYGON', targetName: 'STARMIE', newType: 'Water', line: 'ConvertedToTargetsType' };
    expect(logLines(expandEvent('ConvertedType', payload, CTX).steps))
      .toEqual(["Converted type to STARMIE's!"]);
  });
  it('ConvertedType names the new type under the TransformedIntoType line', () => {
    const payload = { creatureName: 'PORYGON', targetName: 'STARMIE', newType: 'Water', line: 'TransformedIntoType' };
    expect(logLines(expandEvent('ConvertedType', payload, CTX).steps))
      .toEqual(['PORYGON transformed into the WATER-type!']);
  });
});

describe('expandEvent — Screens, Focus Energy & Bide', () => {
  it('ScreenApplied plays the status sound and logs the screen name', () => {
    const { steps } = expandEvent('ScreenApplied', { creatureName: 'MEW', screenName: 'Reflect' }, CTX);
    expect(steps!.some(s => s.kind === 'emit')).toBe(true);   // playStatusSound
    expect(logLines(steps)).toEqual(['MEW was protected by Reflect!']);
  });
  it('FocusEnergyApplied logs the pumped line', () => {
    expect(logLines(expandEvent('FocusEnergyApplied', { creatureName: 'MEW' }, CTX).steps))
      .toEqual(['MEW is getting pumped!']);
  });
  it('BideStoring logs the storing line', () => {
    expect(logLines(expandEvent('BideStoring', { creatureName: 'MEW' }, CTX).steps))
      .toEqual(['MEW is storing energy!']);
  });
  it('BideUnleashed logs the release line, then plays the lunge', () => {
    const { steps } = expandEvent('BideUnleashed', { creatureName: 'MEW', creatureId: 2 }, CTX);
    expect(logLines(steps)).toEqual(['MEW unleashed energy!']);
    expect(kinds(steps)).toEqual(['dispatch', 'wait', 'emit', 'emit', 'awaitAnim']);
    expect(emits(steps)).toEqual([
      { type: 'returnToField', side: 'enemy' },
      { type: 'playMoveAnimation', attackerSide: 'enemy', targetSide: 'player' },
    ]);
  });
});

describe('expandEvent — miss, trap start, Mirror Move, Rage and Haze lines', () => {
  it('an AttackMissed miss names the user, not the move', () => {
    const { steps } = expandEvent('MoveMissed', { attackerName: 'ARTICUNO', moveName: 'rolling-kick', line: 'AttackMissed' }, CTX);
    expect(logLines(steps)).toEqual(["ARTICUNO's attack missed!"]);
  });
  it('a Silent trap start prints nothing', () => {
    const { steps } = expandEvent('BindingStarted', { targetName: 'PIDGEY', targetId: 1, moveName: 'wrap', line: 'Silent' }, CTX);
    expect(logLines(steps)).toEqual([]);
  });
  it('a Squeezed trap start prints the squeezed line', () => {
    const { steps } = expandEvent('BindingStarted', { targetName: 'PIDGEY', targetId: 1, moveName: 'wrap', line: 'Squeezed' }, CTX);
    expect(logLines(steps)).toEqual(['PIDGEY was squeezed by WRAP!']);
  });
  it('MirrorMoveFailed prints the Mirror Move failure line', () => {
    expect(logLines(expandEvent('MirrorMoveFailed', { attackerName: 'PIDGEOT', attackerId: 2 }, CTX).steps))
      .toEqual(['The MIRROR MOVE failed!']);
  });
  it('RageBuilding prints the build line', () => {
    expect(logLines(expandEvent('RageBuilding', { creatureName: 'MANKEY', creatureId: 2 }, CTX).steps))
      .toEqual(["MANKEY's RAGE is building!"]);
  });
  it('a StatusChangesEliminated Haze prints the STATUS line', () => {
    expect(logLines(expandEvent('HazeClearedStages', { line: 'StatusChangesEliminated' }, CTX).steps))
      .toEqual(['All STATUS changes are eliminated!']);
  });
  it('a StatChangesEliminated Haze prints the stat line', () => {
    expect(logLines(expandEvent('HazeClearedStages', { line: 'StatChangesEliminated' }, CTX).steps))
      .toEqual(['All stat changes were eliminated!']);
  });
});

describe('expandEvent — a guard the side held fades', () => {
  it.each([
    ['Player', 'Reflect', "Your POKéMON's REFLECT faded!"],
    ['Opponent', 'LightScreen', "Enemy POKéMON's LIGHT SCREEN fell!"],
    ['Player', 'Mist', "Your POKéMON's MIST faded!"],
    ['Opponent', 'FocusEnergy', "Enemy POKéMON's FOCUS ENERGY faded!"],
  ])('%s %s prints its fade line', (side, effect, line) => {
    expect(logLines(expandEvent('GuardFaded', { side, effect }, CTX).steps)).toEqual([line]);
  });
  it('an unknown guard prints nothing', () => {
    expect(expandEvent('GuardFaded', { side: 'Player', effect: 'Safeguard' }, CTX)).toEqual({});
  });
});

describe('expandEvent — confusion & coins', () => {
  it('ConfusionStarted plays the status sound and logs the line', () => {
    const { steps } = expandEvent('ConfusionStarted', { targetName: 'ARTICUNO' }, CTX);
    expect(steps!.some(s => s.kind === 'emit')).toBe(true);   // playStatusSound
    expect(logLines(steps)).toEqual(['ARTICUNO became confused!']);
  });
  it('ConfusionMessage logs the per-turn confused line', () => {
    expect(logLines(expandEvent('ConfusionMessage', { creatureName: 'MEWTWO' }, CTX).steps))
      .toEqual(['MEWTWO is confused!']);
  });
  it('ConfusionDamage updates HP before the self-hit line', () => {
    const { steps } = expandEvent('ConfusionDamage', { creatureName: 'MEWTWO', creatureId: 1, damage: 12, hpAfter: 88 }, CTX);
    expect(steps![0]).toMatchObject({ kind: 'dispatch', action: { type: 'UPDATE_HP', id: 1, hp: 88 } });
    expect(logLines(steps)).toEqual(['MEWTWO hurt itself in confusion!']);
  });
  it('ConfusionCleared logs the Gen 1 confused-no-more line', () => {
    expect(logLines(expandEvent('ConfusionCleared', { creatureName: 'MEWTWO' }, CTX).steps))
      .toEqual(["MEWTWO's confused no more!"]);
  });
  it('CoinsScattered logs the Gen 1 Pay Day line', () => {
    expect(logLines(expandEvent('CoinsScattered', { sourceName: 'MEOWTH', amount: 100 }, CTX).steps))
      .toEqual(['Coins scattered everywhere!']);
  });
});

describe('expandEvent — faint side resolves against the player id', () => {
  it('player faint targets the player sprite', () => {
    const { steps } = expandEvent('CreatureFainted', { name: 'MEWTWO', id: 1 }, CTX);
    const emit = steps!.find(s => s.kind === 'emit') as Extract<Step, { kind: 'emit' }>;
    expect(emit.command).toEqual({ type: 'playFaintAnimation', side: 'player' });
  });
  it('enemy faint targets the enemy sprite', () => {
    const { steps } = expandEvent('CreatureFainted', { name: 'ARTICUNO', id: 2 }, CTX);
    const emit = steps!.find(s => s.kind === 'emit') as Extract<Step, { kind: 'emit' }>;
    expect(emit.command).toEqual({ type: 'playFaintAnimation', side: 'enemy' });
  });
  it.each([
    ['player', 'MEWTWO', 1],
    ['enemy', 'ARTICUNO', 2],
  ])('%s faint clears that side\'s status badge before the line', (_side, name, id) => {
    const { steps } = expandEvent('CreatureFainted', { name, id }, CTX);
    expect(dispatched(steps)).toEqual([
      { type: 'CLEAR_STATUS', id },
      expect.objectContaining({ type: 'LOG', message: `${name} fainted!` }),
    ]);
  });
});

// The run-layer arms (Poké Center recovery, endless-chain game-over, the honest XP bar) are the newest
// features; the C# WebEventContractTests guards that each has an arm — these pin what the arm renders.
describe('expandEvent — run layer (recovery, run-end, XP)', () => {
  const actions = (steps: Step[] = []) =>
    steps.filter((s): s is Extract<Step, { kind: 'dispatch' }> => s.kind === 'dispatch').map(s => s.action);

  it('raises the Poké Center recovery modal after announcing it', () => {
    const { steps } = expandEvent('RecoveryOffered', { creatureName: 'MEWTWO', speciesId: 150, battlesWon: 3 }, CTX);
    expect(logLines(steps)).toEqual(['MEWTWO reached a Poké Center!']);
    expect(actions(steps)).toContainEqual({ type: 'SHOW_RECOVERY', creatureName: 'MEWTWO', speciesId: 150, battlesWon: 3 });
  });

  it('fills HP and clears any status when the heal is accepted (PlayerRecovered)', () => {
    const { steps } = expandEvent('PlayerRecovered', { creatureName: 'MEWTWO', creatureId: 1, hpAfter: 226 }, CTX);
    expect(logLines(steps)).toEqual(['MEWTWO was fully healed!']);
    expect(actions(steps)).toContainEqual({ type: 'UPDATE_HP', id: 1, hp: 226 });
    expect(actions(steps)).toContainEqual({ type: 'CLEAR_STATUS', id: 1 });
  });

  it('announces the run summary and flips to game-over on RunEnded (plural wins)', () => {
    const { steps } = expandEvent('RunEnded', { battlesWon: 5, finalLevel: 22, finalCreatureName: 'MEWTWO' }, CTX);
    expect(logLines(steps)).toEqual(['MEWTWO fainted! Run over — 5 wins, reached level 22.']);
    expect(actions(steps)).toContainEqual({ type: 'RUN_ENDED', battlesWon: 5, finalLevel: 22 });
  });

  it('uses the singular "win" in the run summary after exactly one win', () => {
    const { steps } = expandEvent('RunEnded', { battlesWon: 1, finalLevel: 8, finalCreatureName: 'PIKACHU' }, CTX);
    expect(logLines(steps)).toEqual(['PIKACHU fainted! Run over — 1 win, reached level 8.']);
  });

  it('fills the XP bar by the awarded amount on ExperienceGained', () => {
    const { steps } = expandEvent('ExperienceGained', { creatureName: 'MEWTWO', amount: 137 }, CTX);
    expect(logLines(steps)).toEqual(['MEWTWO gained 137 EXP. Points!']);
    expect(actions(steps)).toContainEqual({ type: 'XP_GAIN', amount: 137 });
  });

  // A participant that fought and was switched back out earns the same share as the finisher, but it is not the
  // creature on the field — its gain is logged, and the on-field XP bar must NOT move for it.
  it('logs an off-field participant’s award without moving the on-field XP bar', () => {
    const { steps } = expandEvent(
      'ExperienceGained',
      { creatureName: 'PIKACHU', amount: 137, onBench: true },
      CTX,
    );
    expect(logLines(steps)).toEqual(['PIKACHU gained 137 EXP. Points!']);
    expect(actions(steps)).not.toContainEqual({ type: 'XP_GAIN', amount: 137 });
  });
});

describe('expandEvent — items', () => {
  it('narrates an item use, uppercasing the slug', () => {
    const { steps } = expandEvent('ItemUsed', { itemName: 'super-potion', targetName: 'MEWTWO' }, CTX);
    expect(logLines(steps)).toEqual(['Used SUPER POTION on MEWTWO!']);
  });

  it('narrates a status-only Full Restore as the use plus the cure, with no "regained health!" line', () => {
    const used = expandEvent('ItemUsed', { itemName: 'full-restore', targetName: 'MEWTWO' }, CTX);
    const cleared = expandEvent(
      'StatusCleared',
      { creatureName: 'MEWTWO', creatureId: 7, wasStatus: 'Paralysis' },
      CTX,
    );
    expect(logLines([...(used.steps ?? []), ...(cleared.steps ?? [])])).toEqual([
      'Used FULL RESTORE on MEWTWO!',
      'MEWTWO was cured of paralysis!',
    ]);
  });

  it('narrates a PP restore with the formatted move name', () => {
    const { steps } = expandEvent('PpRestored', { creatureName: 'MEWTWO', moveName: 'ice-beam', ppAfter: 24 }, CTX);
    expect(logLines(steps)).toEqual(["MEWTWO's ICE BEAM PP was restored!"]);
  });

  it('reads the Gen 1 "won\'t have any effect" line on a failed item use', () => {
    const { steps } = expandEvent('ItemUseFailed', { itemName: 'potion' }, CTX);
    expect(logLines(steps)).toEqual(["It won't have any effect!"]);
  });

  it('prints both Gen 1 lines when a trainer blocks a ball, then reopens the bag', () => {
    const { steps } = expandEvent('ItemUseFailed', { itemName: 'master-ball', cause: 'BlockedByTrainer' }, CTX);
    expect(logLines(steps)).toEqual(['The trainer blocked the BALL!', "Don't be a thief!"]);
    expect(dispatched(steps).map(a => a.type)).toEqual(['LOG', 'LOG', 'ITEM_USE_FAILED']);
  });

  it('a failed item use asks the screen to reopen the bag after its line', () => {
    const { steps } = expandEvent('ItemUseFailed', { itemName: 'potion' }, CTX);
    expect(dispatched(steps).map(a => a.type)).toEqual(['LOG', 'ITEM_USE_FAILED']);
  });

  it('narrates a Revive (the bench member\'s HP repaints off the PartyUpdated that follows)', () => {
    const { steps } = expandEvent('Revived', { creatureName: 'BULBASAUR', hpRestored: 100, hpAfter: 100 }, CTX);
    expect(logLines(steps)).toEqual(['BULBASAUR was revived!']);
  });
});

describe('healSummary — Quick Heal reward card tag', () => {
  it('lists only the components the option carries, in HP · CURE · PP order', () => {
    expect(healSummary({ hpRestore: 24, cureStatus: true, restoreLowPp: true })).toBe('+24 HP · CURE · PP');
  });

  it('omits the HP part when nothing is restored', () => {
    expect(healSummary({ hpRestore: 0, cureStatus: true, restoreLowPp: false })).toBe('CURE');
    expect(healSummary({ hpRestore: 0, cureStatus: false, restoreLowPp: true })).toBe('PP');
  });

  it('shows only HP when that is the sole component', () => {
    expect(healSummary({ hpRestore: 12, cureStatus: false, restoreLowPp: false })).toBe('+12 HP');
  });

  it('falls back to RESTORE when (defensively) nothing is set', () => {
    expect(healSummary({ hpRestore: 0, cureStatus: false, restoreLowPp: false })).toBe('RESTORE');
  });
});

describe('expandEvent — party & acquisition (Phase 4 Stage 1c)', () => {
  const dispatchedOf = (steps: Step[] = [], type: string): Action[] =>
    dispatched(steps).filter(a => a.type === type);

  it('AcquisitionOffered parses the offer and raises the blocking modal', () => {
    const { steps } = expandEvent('AcquisitionOffered', {
      source: 'ThemedDraft', speciesId: 25, name: 'PIKACHU', level: 12, types: ['Electric'],
      maxHp: 34, partyFull: true,
      party: [{ speciesId: 4, name: 'CHARMANDER', level: 14, hp: 20, maxHp: 40, status: 'Burn', isLead: true }],
    }, CTX);
    const show = dispatchedOf(steps, 'SHOW_ACQUISITION')[0] as Extract<Action, { type: 'SHOW_ACQUISITION' }>;
    expect(show.offer.name).toBe('PIKACHU');
    expect(show.offer.partyFull).toBe(true);
    expect(show.offer.types).toEqual(['Electric']);
    expect(show.offer.party[0].name).toBe('CHARMANDER');
    expect(show.offer.party[0].isLead).toBe(true);
  });

  it('PartyUpdated dispatches PARTY_SET with the parsed members (no log line)', () => {
    const { steps } = expandEvent('PartyUpdated', {
      members: [
        { speciesId: 6, name: 'CHARIZARD', level: 36, hp: 100, maxHp: 120, status: 'None', isLead: true },
        { speciesId: 9, name: 'BLASTOISE', level: 34, hp: 0, maxHp: 110, status: 'None', isLead: false },
      ],
    }, CTX);
    const set = dispatchedOf(steps, 'PARTY_SET')[0] as Extract<Action, { type: 'PARTY_SET' }>;
    expect(set.members).toHaveLength(2);
    expect(set.members[1].name).toBe('BLASTOISE');
    expect(set.members[1].hp).toBe(0);
    expect(logLines(steps)).toEqual([]); // roster refresh carries no battle-log line
  });

  it('CreatureAcquired logs "joined the party" — with the released member on a full-party swap', () => {
    expect(logLines(expandEvent('CreatureAcquired',
      { name: 'PIKACHU', speciesId: 25, replaced: false, replacedName: null }, CTX).steps))
      .toEqual(['PIKACHU joined the party!']);
    expect(logLines(expandEvent('CreatureAcquired',
      { name: 'PIKACHU', speciesId: 25, replaced: true, replacedName: 'RATTATA' }, CTX).steps))
      .toEqual(['PIKACHU joined the party! (RATTATA was released.)']);
  });

  const PC = { name: '', transferred: '{POKEMON} sent!', stored: '{POKEMON} in.', takenOut: '{POKEMON} out. Got {POKEMON}.' };

  it('SentToPc logs the generation\'s transfer line', () => {
    expect(logLines(expandEvent('SentToPc', { name: 'PIDGEY' }, { ...CTX, pc: PC }).steps)).toEqual(['PIDGEY sent!']);
  });

  it('StorageOffered pins the Poké Center and opens the PC with both lists and both limits', () => {
    const member = { speciesId: 16, id: 7, name: 'PIDGEY', level: 5, hp: 20, maxHp: 20, status: 'None', isLead: false };
    const { steps } = expandEvent('StorageOffered', { party: [], stored: [member], partyCapacity: 6, pcCapacity: 240 }, CTX);
    expect(dispatched(steps)[0]).toEqual({ type: 'MAP_PIN_TO_REST' });
    expect(dispatchedOf(steps, 'SHOW_STORAGE')).toEqual([
      { type: 'SHOW_STORAGE', party: [], stored: [member], partyCapacity: 6, pcCapacity: 240 },
    ]);
  });

  it.each([
    [{ storedName: 'PIDGEY', takenOutName: null }, ['PIDGEY in.']],
    [{ storedName: null, takenOutName: 'ONIX' }, ['ONIX out. Got ONIX.']],
    [{ storedName: 'PIDGEY', takenOutName: 'ONIX' }, ['PIDGEY in.', 'ONIX out. Got ONIX.']],
  ])('StorageChanged %o updates the lists and logs who moved', (names, lines) => {
    const { steps } = expandEvent('StorageChanged', { ...names, party: [], stored: [] }, { ...CTX, pc: PC });
    expect(logLines(steps)).toEqual(lines);
    expect(dispatchedOf(steps, 'STORAGE_CHANGED')).toEqual([{ type: 'STORAGE_CHANGED', party: [], stored: [] }]);
  });

  it('AcquisitionDeclined logs the left-in-the-wild line', () => {
    expect(logLines(expandEvent('AcquisitionDeclined', { name: 'PIKACHU' }, CTX).steps))
      .toEqual(['Left PIKACHU in the wild.']);
  });
});

describe('expandEvent — between-biome lead choice (Stage 1d)', () => {
  const dispatchedOf = (steps: Step[] = [], type: string): Action[] =>
    dispatched(steps).filter(a => a.type === type);

  it('LeadChoiceOffered raises the blocking lead picker with the parsed roster', () => {
    const { steps } = expandEvent('LeadChoiceOffered', {
      party: [
        { speciesId: 6, name: 'CHARIZARD', level: 36, hp: 100, maxHp: 120, status: 'None', isLead: true },
        { speciesId: 9, name: 'BLASTOISE', level: 34, hp: 80, maxHp: 110, status: 'Poison', isLead: false },
      ],
    }, CTX);
    const show = dispatchedOf(steps, 'SHOW_LEAD_CHOICE')[0] as Extract<Action, { type: 'SHOW_LEAD_CHOICE' }>;
    expect(show.party).toHaveLength(2);
    expect(show.party[0].isLead).toBe(true);
    expect(show.party[1].name).toBe('BLASTOISE');
    expect(show.party[1].status).toBe('Poison');
  });

  it('LeadChanged swaps the player sprite to the new lead and logs the "is now your lead" line', () => {
    const { steps } = expandEvent('LeadChanged', { name: 'BLASTOISE', speciesId: 9 }, CTX);
    const swap = emits(steps).find(c => c.type === 'swapPlayerCreature') as Extract<
      import('./timeline').BridgeCommand, { type: 'swapPlayerCreature' }
    >;
    expect(swap.speciesId).toBe(9);
    expect(logLines(steps)).toEqual(['BLASTOISE is now your lead!']);
    // …and retargets the player HUD (no CreatureSwitchedIn follows); level/HP/status come from the roster.
    const retarget = dispatchedOf(steps, 'LEAD_CHANGED')[0] as Extract<Action, { type: 'LEAD_CHANGED' }>;
    expect(retarget.name).toBe('BLASTOISE');
    expect(retarget.speciesId).toBe(9);
  });
});

describe('expandEvent — forced faint-switch (Stage 3)', () => {
  const dispatchedOf = (steps: Step[] = [], type: string): Action[] =>
    dispatched(steps).filter(a => a.type === type);

  it('SwitchInOffered raises the blocking forced picker with the parsed roster + fainted name', () => {
    const { steps } = expandEvent('SwitchInOffered', {
      faintedName: 'CHARIZARD',
      party: [
        { speciesId: 6, name: 'CHARIZARD', level: 36, hp: 0, maxHp: 120, status: 'None', isLead: true },
        { speciesId: 9, name: 'BLASTOISE', level: 34, hp: 90, maxHp: 110, status: 'Poison', isLead: false },
      ],
    }, CTX);
    const show = dispatchedOf(steps, 'SHOW_SWITCH_IN')[0] as Extract<Action, { type: 'SHOW_SWITCH_IN' }>;
    expect(show.faintedName).toBe('CHARIZARD');
    expect(show.party).toHaveLength(2);
    expect(show.party[0].hp).toBe(0); // the fainted lead — the modal disables it
    expect(show.party[1].name).toBe('BLASTOISE');
  });

  it('MimicChoiceOffered raises the blocking Mimic picker with the foe\'s moves in slot order, logging nothing', () => {
    const { steps } = expandEvent('MimicChoiceOffered', { creatureName: 'DITTO', creatureId: 7, moves: ['tackle', 'growl'] }, CTX);
    const show = dispatchedOf(steps, 'SHOW_MIMIC_CHOICE')[0] as Extract<Action, { type: 'SHOW_MIMIC_CHOICE' }>;
    expect(show).toEqual({ type: 'SHOW_MIMIC_CHOICE', creatureName: 'DITTO', moves: ['tackle', 'growl'] });
    expect(logLines(steps)).toEqual([]);
  });

  it('CreatureSwitchedIn swaps the player sprite, retargets the nameplate, and logs the send-in', () => {
    const { steps } = expandEvent('CreatureSwitchedIn',
      { name: 'BLASTOISE', speciesId: 9, level: 34, hp: 90, maxHp: 110, status: 'Poison' }, CTX);
    const swap = emits(steps).find(c => c.type === 'swapPlayerCreature') as Extract<
      import('./timeline').BridgeCommand, { type: 'swapPlayerCreature' }
    >;
    expect(swap.speciesId).toBe(9);
    const set = dispatchedOf(steps, 'SWITCHED_IN')[0] as Extract<Action, { type: 'SWITCHED_IN' }>;
    expect(set).toMatchObject({ name: 'BLASTOISE', speciesId: 9, level: 34, hp: 90, maxHp: 110, status: 'Poison' });
    expect(logLines(steps)).toEqual(['Go! BLASTOISE!']);
  });
});

// Creature Identity (ARCHITECTURE.md §2.2). The player's PIDGEY (id 1) against a wild PIDGEY (id 2): every name in these
// payloads is identical, so only the id can say whose hit / faint / transform / HP this is. Before id routing the
// enemy's hits animated on the player's sprite and its HP/status landed on the player's bar.
describe('expandEvent — same-named combatants are told apart by id', () => {
  const PIDGEY_CTX = { playerId: 1 };
  const shakeSide = (targetId: number) =>
    (emits(expandEvent('DamageDealt',
      { targetName: 'PIDGEY', targetId, damage: 5, typeEffectiveness: 1, hpAfter: 20, isCrit: false }, PIDGEY_CTX).steps)
      .find(c => c.type === 'playDamageShake') as { side: string }).side;

  it('a hit on the wild PIDGEY jolts the enemy sprite; a hit on yours jolts the player sprite', () => {
    expect(shakeSide(2)).toBe('enemy');
    expect(shakeSide(1)).toBe('player');
  });

  it('the wild PIDGEY\'s HP update targets the enemy id, not the player\'s', () => {
    const { steps } = expandEvent('DamageDealt',
      { targetName: 'PIDGEY', targetId: 2, damage: 5, typeEffectiveness: 1, hpAfter: 20, isCrit: false }, PIDGEY_CTX);
    expect(dispatched(steps)).toContainEqual({ type: 'UPDATE_HP', id: 2, hp: 20 });
    expect(dispatched(steps)).not.toContainEqual({ type: 'UPDATE_HP', id: 1, hp: 20 });
  });

  it('the lunge runs from the attacker\'s side toward the other, whichever PIDGEY attacked', () => {
    const lunge = (attackerId: number) =>
      emits(expandEvent('MoveUsed', { attackerName: 'PIDGEY', attackerId, moveName: 'tackle' }, PIDGEY_CTX).steps)
        .find(c => c.type === 'playMoveAnimation');
    expect(lunge(1)).toEqual({ type: 'playMoveAnimation', attackerSide: 'player', targetSide: 'enemy' });
    expect(lunge(2)).toEqual({ type: 'playMoveAnimation', attackerSide: 'enemy', targetSide: 'player' });
  });

  it('a faint animates the sprite of the PIDGEY that fainted', () => {
    const faint = (id: number) =>
      emits(expandEvent('CreatureFainted', { name: 'PIDGEY', id }, PIDGEY_CTX).steps)
        .find(c => c.type === 'playFaintAnimation');
    expect(faint(2)).toEqual({ type: 'playFaintAnimation', side: 'enemy' });
    expect(faint(1)).toEqual({ type: 'playFaintAnimation', side: 'player' });
  });

  it('a Transform morphs the sprite of the PIDGEY that transformed', () => {
    const morph = (creatureId: number) =>
      emits(expandEvent('TransformedInto',
        { creatureName: 'PIDGEY', creatureId, targetName: 'PIDGEY', targetId: 3 - creatureId, intoSpeciesId: 25 }, PIDGEY_CTX).steps)
        .find(c => c.type === 'transformSprite');
    expect(morph(2)).toEqual({ type: 'transformSprite', side: 'enemy', speciesId: 25 });
    expect(morph(1)).toEqual({ type: 'transformSprite', side: 'player', speciesId: 25 });
  });

  it('status and status-clear updates carry the id of the PIDGEY they hit', () => {
    const applied = expandEvent('StatusApplied', { targetName: 'PIDGEY', targetId: 2, status: 'Burn' }, PIDGEY_CTX);
    expect(dispatched(applied.steps)).toContainEqual({ type: 'UPDATE_STATUS', id: 2, status: 'Burn' });
    const cleared = expandEvent('StatusCleared', { creatureName: 'PIDGEY', creatureId: 2, wasStatus: 'Burn' }, PIDGEY_CTX);
    expect(dispatched(cleared.steps)).toContainEqual({ type: 'CLEAR_STATUS', id: 2 });
  });

  it('BattleEnded is a win only when the winner is the player\'s PIDGEY, not merely a PIDGEY', () => {
    expect(expandEvent('BattleEnded', { winnerName: 'PIDGEY', winnerId: 1 }, PIDGEY_CTX).steps).toBeDefined();
    expect(expandEvent('BattleEnded', { winnerName: 'PIDGEY', winnerId: 2 }, PIDGEY_CTX)).toEqual({});
  });

  it('a bench twin\'s evolution renames by the twin\'s id, not the lead\'s', () => {
    const { steps } = expandEvent('CreatureEvolved', {
      fromName: 'PIDGEY', toName: 'PIDGEOTTO', creatureId: 8, fromSpeciesId: 16, toSpeciesId: 17, toSpeciesName: 'PIDGEOTTO',
    }, PIDGEY_CTX);
    expect(dispatched(steps)).toContainEqual({ type: 'CREATURE_RENAMED', id: 8, toName: 'PIDGEOTTO', toSpeciesId: 17 });
    expect(emits(steps)).toEqual([]);
    expect((steps ?? []).some(x => x.kind === 'awaitAnim')).toBe(false);
    expect(logLines(steps)).toEqual(['PIDGEY evolved into PIDGEOTTO!']);
  });
});

describe('evolution screen', () => {
  const evolved = (creatureId: number, fromName: string, toSpeciesName: string) =>
    expandEvent('CreatureEvolved', {
      fromName, toName: toSpeciesName, creatureId, fromSpeciesId: creatureId, toSpeciesId: creatureId + 1, toSpeciesName,
    }, CTX).steps ?? [];
  const screenActions = (steps: Step[]) => dispatched(steps).filter(a => a.type.endsWith('_EVOLUTION_SCREEN'));

  it.each([['benched', 37], ['on-field', CTX.playerId]])('opens once with both forms for a %s Pokémon', (_, id) => {
    expect(screenActions(evolved(id, 'VULPIX', 'NINETALES'))).toEqual([
      { type: 'SHOW_EVOLUTION_SCREEN', fromName: 'VULPIX', toSpeciesName: 'NINETALES', fromSpeciesId: id, toSpeciesId: id + 1 },
      { type: 'HIDE_EVOLUTION_SCREEN' },
    ]);
  });

  it('swaps the field sprite and the nameplate while the screen still covers them', () => {
    const order = evolved(CTX.playerId, 'VULPIX', 'NINETALES').flatMap(s =>
      s.kind === 'emit' ? [s.command.type] : s.kind === 'dispatch' ? [s.action.type] : s.kind === 'awaitEvolutionScreen' ? [s.kind] : []);
    expect(order).toEqual([
      'SHOW_EVOLUTION_SCREEN', 'evolvePlayerSprite', 'awaitEvolutionScreen', 'CREATURE_RENAMED', 'HIDE_EVOLUTION_SCREEN', 'LOG',
    ]);
  });

  it('two in a row play one after the other, and a stray battlefield signal does not close one early', async () => {
    vi.useFakeTimers();
    try {
      const seen: string[] = [];
      const runner = createTimelineRunner(a => {
        if (a.type === 'SHOW_EVOLUTION_SCREEN') seen.push(`show ${a.toSpeciesName}`);
        if (a.type === 'HIDE_EVOLUTION_SCREEN') seen.push('hide');
      });
      runner.enqueue(evolved(37, 'VULPIX', 'NINETALES'));
      runner.enqueue(evolved(CTX.playerId, 'PIDGEY', 'PIDGEOTTO'));

      await vi.advanceTimersByTimeAsync(1000);
      bridge.emit('animationComplete', undefined);
      await vi.advanceTimersByTimeAsync(1000);
      expect(seen).toEqual(['show NINETALES']);

      bridge.emit('evolutionScreenComplete', undefined);
      await vi.advanceTimersByTimeAsync(1000);
      expect(seen).toEqual(['show NINETALES', 'hide', 'show PIDGEOTTO']);
      runner.stop();
    } finally {
      vi.useRealTimers();
    }
  });

  it('a screen that never reports back still lets the queue go on', async () => {
    vi.useFakeTimers();
    try {
      const seen: string[] = [];
      createTimelineRunner(a => seen.push(a.type)).enqueue(evolved(37, 'VULPIX', 'NINETALES'));
      await vi.advanceTimersByTimeAsync(10_000);
      expect(seen).toContain('HIDE_EVOLUTION_SCREEN');
      expect(seen.at(-1)).toBe('ANIMATING_DONE');
    } finally {
      vi.useRealTimers();
    }
  });
});