import type { Species } from '../types/Species';
import { saveActiveGame } from './activeGame';
import type { GameMode } from './gameMode';
import { buildStartGameRequest } from './startGameRequest';

export interface RunChoice {
  mode: GameMode;
  species: Species;
  level: number;
  difficulty: string;
  generation: string;
  nickname: string | null;
  /** As typed; blank is the generation's default. */
  playerName: string;
}

/** Starts the run, saves it for resume, and returns the battle page's route state. */
export async function startRun(choice: RunChoice, search: string) {
  const { mode, species, level, generation } = choice;
  const query = new URLSearchParams(search);
  const body = buildStartGameRequest({
    mode,
    speciesId: species.id,
    level,
    difficulty: choice.difficulty,
    generation,
    nickname: choice.nickname,
    playerName: choice.playerName,
    seedParam: query.get('seed'),
    forceDraftParam: query.get('forceDraft'),
    masterBallParam: query.get('masterBall'),
    forceStoneParam: query.get('forceStone'),
  });
  const res = await fetch('/api/game/start', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  });
  if (!res.ok) throw new Error(`HTTP ${res.status}`);
  const { gameId } = await res.json() as { gameId: string };
  const run = { gameId, species, level, generation, mode };
  saveActiveGame(run);
  return run;
}
