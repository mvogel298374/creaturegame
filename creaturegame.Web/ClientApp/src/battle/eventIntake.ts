import { expandEvent, type Expansion, type Payload } from './timeline';
import {
  isReplayOfKnownState, afterAcceptedEvent, afterPromptAnswered, afterPromptRestored, type ReplayView,
} from './replayDedupe';
import { nextFoeId, nextPlayerId } from './playerIdentity';
import { arrivalBoss, nextBossArrival, NO_BOSS_ARRIVAL, type BossArrival } from './bossTrainer';
import { nextStop, NO_STOP, trainerAt, type Stop } from './trainer';
import { presentationFor } from '../generations/presentation';
import type { PromptKey } from '../hooks/battleReducer';

// useBattleHub's per-event bookkeeping, pure so Vitest drives the real sequence (RECONNECT_RESILIENCE.md R1d-d).
export interface Intake {
  tracker: Omit<ReplayView, 'enemyId'>;
  playerId: number;
  foeId: number;
  encounterIndex: number;
  stop: Stop;
  generation: string | null;
  trainerName: string;
  bossArrival: BossArrival;
}

export const FRESH_INTAKE: Intake = {
  tracker: { mapPlaces: null, arrivedBiomeId: null, planBiomeId: null, openPrompt: null },
  playerId: 0,
  foeId: 0,
  encounterIndex: 0,
  stop: NO_STOP,
  generation: null,
  trainerName: '',
  bossArrival: NO_BOSS_ARRIVAL,
};

// Null when the event only re-sends state the client already holds (replayDedupe.ts).
export function intakeEvent(
  intake: Intake,
  eventType: string,
  payload: Payload,
  screen: { enemyId: number },
): { intake: Intake; expansion: Expansion } | null {
  const replayView = { ...intake.tracker, enemyId: screen.enemyId };
  if (isReplayOfKnownState(eventType, payload, replayView)) return null;
  const { mapPlaces, arrivedBiomeId, planBiomeId, openPrompt } = afterAcceptedEvent(eventType, payload, replayView);
  const next: Intake = {
    tracker: { mapPlaces, arrivedBiomeId, planBiomeId, openPrompt },
    // Retargeted BEFORE the event expands, so the newly-named creature's own moves are sided correctly.
    playerId: nextPlayerId(eventType, payload, intake.playerId),
    foeId: nextFoeId(eventType, payload, intake.foeId),
    encounterIndex: intake.encounterIndex + (eventType === 'BattleStarted' ? 1 : 0),
    stop: nextStop(eventType, payload, intake.stop),
    generation: eventType === 'RunPresentationRevealed' ? payload.generation as string : intake.generation,
    trainerName: eventType === 'RunPresentationRevealed' ? (payload.trainerName as string) ?? '' : intake.trainerName,
    bossArrival: nextBossArrival(eventType, payload, intake.bossArrival),
  };
  const boss = arrivalBoss(next.bossArrival);
  const presentation = presentationFor(next.generation);
  const expansion = expandEvent(eventType, payload, {
    playerId: next.playerId,
    foe: { id: next.foeId, label: presentation.foeName },
    pc: presentation.pc,
    levelUpJingle: presentation.levelUpJingle,
    badges: presentation.badges,
    trainerName: next.trainerName,
    encounterIndex: next.encounterIndex,
    bossTrainerName: boss.name,
    bossIsLeader: boss.isLeader,
    trainer: trainerAt(next.bossArrival, next.stop, presentation.trainers),
    trainerUsedItem: presentation.trainers.usedItem,
    biomeName: next.bossArrival.biomeName,
  });
  return { intake: next, expansion };
}

export const intakePromptAnswered = (intake: Intake, key: PromptKey): Intake =>
  ({ ...intake, tracker: afterPromptAnswered(intake.tracker, key) });

export const intakePromptRestored = (intake: Intake, key: PromptKey): Intake =>
  ({ ...intake, tracker: afterPromptRestored(intake.tracker, key) });
