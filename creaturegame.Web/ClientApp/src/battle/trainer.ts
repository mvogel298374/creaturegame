import type { TrainerCast, TrainerPicture } from '../generations/presentation';
import { arrivalBoss, bossTitle, hashString, type BossArrival } from './bossTrainer';

// Design: docs/SPRITE_PRESENTATION.md → "The trainer intro".
export interface Stop {
  kind: string | null;
  /** 1 for the place's first stop. */
  number: number;
}

export const NO_STOP: Stop = { kind: null, number: 0 };

export function nextStop(eventType: string, payload: Record<string, unknown>, current: Stop): Stop {
  switch (eventType) {
    case 'BiomeEntered':   return { ...current, number: 0 };
    case 'RunNodeEntered': return { kind: payload.kind as string, number: current.number + 1 };
    case 'RunMapSnapshot':
      return { kind: (payload.currentNodeKind as string | null) ?? null, number: (payload.nodesEntered as number) ?? 0 };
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
}

export function trainerAt(view: BossArrival, stop: Stop, cast: TrainerCast): Trainer | null {
  const found = whoWaits(view, stop, cast);
  if (!found) return null;
  const fill = (line: string) => line.replace('{TRAINER}', found.title);
  return { ...found, wantsToFight: fill(cast.wantsToFight), sentOut: fill(cast.sentOut) };
}

function whoWaits(view: BossArrival, stop: Stop, cast: TrainerCast): Pick<Trainer, 'title' | 'picture'> | null {
  if (stop.kind === 'BossBattle') {
    const boss = arrivalBoss(view);
    if (!boss.isLeader) return { title: bossTitle(boss), picture: cast.bosses[boss.name]?.picture };
    const leader = cast.leaders[boss.name];
    return { title: bossTitle({ ...boss, name: leader?.name ?? boss.name }), picture: leader?.picture };
  }
  if (stop.kind !== 'EliteBattle') return null;
  const type = view.map.biomes.find(b => b.id === view.biomeId)?.types[0];
  const classes = (type && cast.classesByType[type]) || cast.otherClasses;
  if (classes.length === 0) return null;
  const { name, picture } = classes[hashString(`${view.biomeId}|${view.nodePlan.join(',')}|${stop.number}`) % classes.length];
  return { title: name, picture };
}
