// The POST /api/game/start body: pure so both the seed-parsing quirk and the nickname's presence/absence can
// be pinned by Vitest without touching window.location or fetch (StarterSelection.tsx is otherwise untestable
// without a jsdom/RTL harness this repo doesn't have — docs/TODO.md, Creature Naming, DoR #6).
export type GameMode = 'Story' | 'Sandbox';

export interface StartGameRequestBody {
  mode: GameMode;
  speciesId: number;
  level: number;
  difficulty: string;
  generation: string;
  seed?: number;
  nickname?: string;
  forceDraft?: boolean;
  masterBall?: boolean;
  forceStone?: boolean;
}

export function buildStartGameRequest(params: {
  mode: GameMode;
  speciesId: number;
  level: number;
  difficulty: string;
  generation: string;
  nickname: string | null;
  seedParam: string | null;
  // The optional ?forceDraft=1 URL flag (E2E only): asks the server to skip the themed-draft cadence so a run
  // reaches a party of two without a seed walk. A request, not a grant — the server honours it only under Dev
  // Mode (ARCHITECTURE.md §2.7), so it is inert against a production backend.
  forceDraftParam?: string | null;
  // ?masterBall=1, under the same Dev Mode rule: start with a Master Ball.
  masterBallParam?: string | null;
  // ?forceStone=1, under the same Dev Mode rule: rewards offer a stone while the party can use one.
  forceStoneParam?: string | null;
}): StartGameRequestBody {
  const body: StartGameRequestBody = {
    mode: params.mode,
    speciesId: params.speciesId,
    level: params.level,
    difficulty: params.difficulty,
    generation: params.generation,
  };

  // An optional ?seed=<int> in the URL forces the run's seed (deterministic replay / E2E); the backend
  // otherwise picks a random one. Only a finite integer is forwarded — anything else falls through to the
  // server's random seed.
  const seed = params.seedParam !== null && params.seedParam.trim() !== ''
    ? Number(params.seedParam)
    : NaN;
  if (Number.isInteger(seed)) body.seed = seed;

  // A cancelled/blank nickname omits the key entirely — the server's own NicknameRules.Normalize falls back
  // to the species-default name either way, so there is nothing to send.
  if (params.nickname) body.nickname = params.nickname;

  // Only the exact value "1" opts in; absent (the normal case) omits the key entirely.
  if (params.forceDraftParam === '1') body.forceDraft = true;
  if (params.masterBallParam === '1') body.masterBall = true;
  if (params.forceStoneParam === '1') body.forceStone = true;

  return body;
}
