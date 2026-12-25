// Design: docs/SPRITE_PRESENTATION.md → "The evolution screen".
export interface EvolutionFrame {
  form: 'from' | 'to';
  silhouette: boolean;
  ms: number;
}

export const EVOLUTION_LOAD_CAP_MS = 3000;
const FLICKER_MS = 110;
const FLIPS = 8;

export function evolutionFrames(reducedMotion: boolean): EvolutionFrame[] {
  const settled: EvolutionFrame = { form: 'to', silhouette: false, ms: 1800 };
  if (reducedMotion) return [{ form: 'from', silhouette: false, ms: 1200 }, settled];
  const flips = Array.from({ length: FLIPS }, (_, n): EvolutionFrame => ({
    form: n % 2 === 0 ? 'to' : 'from',
    silhouette: true,
    ms: FLICKER_MS,
  }));
  return [{ form: 'from', silhouette: false, ms: 700 }, ...flips, settled];
}

export interface EvolutionScreenDeps {
  load: () => Promise<unknown>;
  show: (frame: EvolutionFrame) => void;
  cry: () => void;
  done: () => void;
  delay: (ms: number) => Promise<void>;
  cancelled: () => boolean;
}

export async function playEvolutionScreen(frames: readonly EvolutionFrame[], deps: EvolutionScreenDeps): Promise<void> {
  await Promise.race([deps.load().catch(() => {}), deps.delay(EVOLUTION_LOAD_CAP_MS)]);
  for (const [i, frame] of frames.entries()) {
    if (deps.cancelled()) return;
    deps.show(frame);
    if (i === frames.length - 1) deps.cry();
    await deps.delay(frame.ms);
  }
  if (!deps.cancelled()) deps.done();
}
