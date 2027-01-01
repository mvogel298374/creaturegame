import type { TrainerCast, TrainerPicture } from '../generations/presentation';
import { bossTitle, type Boss } from './bossTrainer';

// Design: docs/SPRITE_PRESENTATION.md → "The trainer intro".
export interface Stop {
  kind: string | null;
  trainerClass: string | null;
}

export const NO_STOP: Stop = { kind: null, trainerClass: null };

export function nextStop(eventType: string, payload: Record<string, unknown>, current: Stop): Stop {
  switch (eventType) {
    case 'BiomeEntered':
      return NO_STOP;
    case 'RunNodeEntered':
      return { kind: payload.kind as string, trainerClass: (payload.trainerClass as string | null) ?? null };
    case 'RunMapSnapshot':
      return {
        kind: (payload.currentNodeKind as string | null) ?? null,
        trainerClass: (payload.currentTrainerClass as string | null) ?? null,
      };
    default: return current;
  }
}

export interface Trainer {
  title: string;
  /** Absent when the generation has no picture of them. */
  picture?: TrainerPicture;
  wantsToFight: string;
  /** Still holds `{POKEMON}`. */
  sentOut: string;
  /** Still holds `{PLAYER}`. */
  defeated: string;
}

export function trainerAt(boss: Boss | null, stop: Stop, cast: TrainerCast): Trainer | null {
  const found = whoWaits(boss, stop, cast);
  if (!found) return null;
  const fill = (line: string) => line.replace('{TRAINER}', found.title);
  return { ...found, wantsToFight: fill(cast.wantsToFight), sentOut: fill(cast.sentOut), defeated: fill(cast.defeated) };
}

function whoWaits(boss: Boss | null, stop: Stop, cast: TrainerCast): Pick<Trainer, 'title' | 'picture'> | null {
  if (stop.kind === 'BossBattle' && boss) {
    const figure = boss.isLeader ? cast.leaders[boss.name] : cast.classes[boss.trainerClass];
    const name = boss.isLeader && figure ? figure.name : boss.name;
    return { title: bossTitle({ ...boss, name }), picture: figure?.picture };
  }
  const elite = stop.kind === 'EliteBattle' && stop.trainerClass ? cast.classes[stop.trainerClass] : undefined;
  return elite ? { title: elite.name, picture: elite.picture } : null;
}
