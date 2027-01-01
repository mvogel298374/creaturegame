import { describe, it, expect } from 'vitest';
import { FRESH_INTAKE, intakeEvent, type Intake } from './eventIntake';
import { expandEvent, type Expansion, type Payload } from './timeline';

type Event = [type: string, payload: Payload];

const YOURS = 1;
const FOE = 2;
const BENCHED = 3;

const logLines = ({ steps = [] }: Expansion): string[] =>
  steps.flatMap(s => (s.kind === 'dispatch' && s.action.type === 'LOG' ? [s.action.message] : []));

const play = (events: Event[]): string[] => {
  let intake: Intake = FRESH_INTAKE;
  return events.flatMap(([type, payload]) => {
    const step = intakeEvent(intake, type, payload, { enemyId: 0 });
    if (!step) return [];
    intake = step.intake;
    return logLines(step.expansion);
  });
};

const started = (enemyId = FOE): Event => ['BattleStarted', {
  playerName: 'PIDGEY', playerId: YOURS, playerSpeciesId: 16, enemyName: 'PIDGEY', enemyId, enemySpeciesId: 16, enemyLevel: 5,
}];

const during = (...events: Event[]) => play([started(), ...events]).slice(1);

// Both are called PIDGEY, so only the id can say whose line it is.
describe('the foe\'s name in the battle log', () => {
  const other = (id: number) => (id === FOE ? YOURS : FOE);
  const user = (id: number) => ({ creatureName: 'PIDGEY', creatureId: id });
  const attacker = (id: number) => ({ attackerName: 'PIDGEY', attackerId: id });
  const target = (id: number) => ({ targetName: 'PIDGEY', targetId: id });
  const source = (id: number) => ({ sourceName: 'PIDGEY', sourceId: id, hpAfter: 5 });

  it.each<[string, (id: number) => Payload, string]>([
    ['MoveUsed', id => ({ ...attacker(id), moveName: 'bide' }), '* used BIDE!'],
    ['RampageContinues', user, '* is thrashing about!'],
    ['BindingContinues', user, "*'s attack continues!"],
    ['MoveMissed', id => ({ ...attacker(id), moveName: 'gust', line: 'AttackMissed' }), "*'s attack missed!"],
    ['MoveMissed', id => ({ ...attacker(id), moveName: 'gust', line: 'MoveNamed' }), "*'s GUST missed!"],
    ['MoveHadNoEffect', target, "It doesn't affect *!"],
    ['MoveUnaffected', id => ({ ...target(id), cause: 'OneHitKo' }), "*'s unaffected!"],
    ['MoveDidntAffect', target, "It didn't affect *!"],
    ['MoveEvaded', target, '* evaded attack!'],
    ['AlreadyAsleep', target, '* is already asleep!'],
    ['NoMovesLeft', user, '* has no moves left!'],
    ['Rested', user, '* went to sleep!'],
    ['SubstituteMade', user, '* made a SUBSTITUTE!'],
    ['SubstituteAlreadyUp', user, '* has a SUBSTITUTE!'],
    ['SubstituteAbsorbedHit', user, 'The SUBSTITUTE took damage for *!'],
    ['SubstituteBroke', user, "*'s SUBSTITUTE broke!"],
    ['SubstituteFaded', user, "*'s SUBSTITUTE faded!"],
    ['DamageDealt', id => ({ ...target(id), damage: 4, typeEffectiveness: 1, hpAfter: 5 }), '* took 4 damage!'],
    ['DamageDealt', id => ({ ...target(id), damage: 0, typeEffectiveness: 0, hpAfter: 5 }), "It doesn't affect *!"],
    ['RecoilDamage', source, '* is hit by recoil!'],
    ['CrashDamage', source, '* kept going and crashed!'],
    ['DrainHealed', id => ({ ...source(id), healAmount: 3 }), '* restored 3 HP!'],
    ['CreatureFainted', id => ({ name: 'PIDGEY', id }), '* fainted!'],
    ['CreatureFled', id => ({ name: 'PIDGEY', id, moveName: 'teleport' }), '* ran from battle!'],
    ['StatusApplied', id => ({ ...target(id), status: 'Burn' }), '* was burned!'],
    ['StatusDamage', id => ({ ...target(id), source: 'Burn', hpAfter: 5 }), '* is hurt by Burn!'],
    ['StatusCleared', id => ({ ...user(id), wasStatus: 'Sleep' }), '* woke up!'],
    ['ActionBlocked', id => ({ ...user(id), reason: 'Sleep' }), '* is fast asleep!'],
    ['ConfusionStarted', target, '* became confused!'],
    ['ConfusionAlready', target, '* is already confused!'],
    ['ConfusionMessage', user, '* is confused!'],
    ['ConfusionDamage', id => ({ ...user(id), hpAfter: 5 }), '* hurt itself in confusion!'],
    ['ConfusionCleared', user, "*'s confused no more!"],
    ['StatStageChanged', id => ({ ...user(id), stat: 'Attack', delta: -1 }), "*'s Attack fell!"],
    ['Healed', id => ({ ...user(id), hpAfter: 5 }), '* regained health!'],
    ['ItemUsed', id => ({ ...target(id), itemName: 'poke-ball' }), 'Used POKE BALL on *!'],
    ['PpRestored', id => ({ ...user(id), moveName: 'gust' }), "*'s GUST PP was restored!"],
    ['MimicLearned', id => ({ ...user(id), moveName: 'gust' }), '* learned GUST!'],
    ['TransformedInto', id => ({ ...user(id), ...target(other(id)), intoSpeciesId: 16 }), '* transformed into PIDGEY!'],
    ['ConvertedType', id => ({ ...user(other(id)), ...target(id), newType: 'Water', line: 'ConvertedToTargetsType' }), "Converted type to *'s!"],
    ['ConvertedType', id => ({ ...user(id), ...target(other(id)), newType: 'Water', line: 'Other' }), '* transformed into the WATER-type!'],
    ['ScreenApplied', id => ({ ...user(id), screenName: 'Reflect' }), '* was protected by Reflect!'],
    ['FocusEnergyApplied', user, '* is getting pumped!'],
    ['BideStoring', user, '* is storing energy!'],
    ['BideUnleashed', user, '* unleashed energy!'],
    ['RageBuilding', user, "*'s RAGE is building!"],
    ['LeechSeedApplied', target, '* was seeded!'],
    ['LeechSeedDamage', id => ({ drainedName: 'PIDGEY', drainedId: id, hpAfter: 5 }), "*'s health was sapped by Leech Seed!"],
    ['Recharging', user, '* must recharge!'],
    ['BindingStarted', id => ({ ...target(id), moveName: 'wrap', line: 'Squeezed' }), '* was squeezed by WRAP!'],
    ['BindingBlocked', user, "* is bound and can't move!"],
    ['FlinchBlocked', user, "* flinched and couldn't move!"],
    ['ChargingUp', id => ({ ...user(id), moveName: 'fly', outOfReach: 'Flying' }), '* flew up high!'],
    ['MoveDisabled', id => ({ ...target(id), moveName: 'gust' }), "*'s GUST was disabled!"],
    ['MoveIsDisabled', id => ({ ...user(id), moveName: 'gust' }), "*'s GUST is disabled!"],
    ['MoveReEnabled', id => ({ ...user(id), moveName: 'gust' }), "*'s GUST is no longer disabled!"],
    ['MistApplied', user, '* became shrouded in mist!'],
    ['StatDropBlocked', user, '* is protected by the mist!'],
  ])('%s says Enemy for the foe only: %#', (type, payload, line) => {
    expect(during([type, payload(FOE)])).toEqual([line.replace('*', 'Enemy PIDGEY')]);
    expect(during([type, payload(YOURS)])).toEqual([line.replace('*', 'PIDGEY')]);
  });

  it('stays bare in the line of a trainer using an item, as in Gen 1', () => {
    expect(during(
      ['ItemUsed', { itemName: 'full-heal', targetName: 'STARMIE', targetId: FOE, trainerName: 'Misty' }],
      ['ItemUsed', { itemName: 'potion', targetName: 'PIDGEY', targetId: YOURS, trainerName: null }],
    )).toEqual(['MISTY used FULL HEAL on STARMIE!', 'Used POTION on PIDGEY!']);
  });

  it('stays bare in the VS line and when the foe is caught', () => {
    expect(play([started()])).toEqual(['PIDGEY VS PIDGEY']);
    expect(during(['CreatureCaught', { name: 'PIDGEY', id: FOE }])).toEqual(['PIDGEY was caught!']);
  });

  it('stays bare for a benched Pokémon that earns EXP', () => {
    expect(during(['ExperienceGained', { creatureName: 'PIDGEY', creatureId: BENCHED, amount: 9, onBench: true }]))
      .toEqual(['PIDGEY gained 9 EXP. Points!']);
  });

  it('is dropped once the fight is over, so a caught foe that joined is one of yours', () => {
    expect(during(
      ['CreatureCaught', { name: 'PIDGEY', id: FOE }],
      ['BattleEnded', { winnerName: 'PIDGEY', winnerId: YOURS }],
      ['Healed', { creatureName: 'PIDGEY', creatureId: FOE, hpAfter: 5 }],
    ).at(-1)).toBe('PIDGEY regained health!');
  });

  it('follows the next foe, and the turn prompt after a refresh', () => {
    const used = (attackerId: number): Event => ['MoveUsed', { attackerName: 'PIDGEY', attackerId, moveName: 'gust' }];
    expect(play([started(), started(7), used(7), used(FOE)]).slice(-2)).toEqual(['Enemy PIDGEY used GUST!', 'PIDGEY used GUST!']);
    expect(play([['TurnStarted', { playerId: YOURS, enemyId: 8, turnNumber: 4 }], used(8)])).toEqual(['Enemy PIDGEY used GUST!']);
  });

  it('takes its wording from the generation, and any name as it is', () => {
    const { steps } = expandEvent('CreatureFainted', { name: "$&'", id: FOE },
      { playerId: YOURS, foe: { id: FOE, label: 'Wild {POKEMON}' } });
    expect(logLines({ steps })).toEqual(["Wild $&' fainted!"]);
  });
});
