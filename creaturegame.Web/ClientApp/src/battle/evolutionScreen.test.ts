import { describe, it, expect } from 'vitest';
import { EVOLUTION_LOAD_CAP_MS, evolutionFrames, playEvolutionScreen, type EvolutionFrame } from './evolutionScreen';
import { EVOLUTION_SCREEN_WAIT_MS } from './timeline';

const run = async (load: () => Promise<unknown>, cancelAfter = Infinity) => {
  const events: string[] = [];
  let shown = 0;
  const show = (f: EvolutionFrame) => { shown++; events.push(f.silhouette ? 'flicker' : f.form); };
  await playEvolutionScreen(evolutionFrames(false), {
    load,
    show,
    cry: () => events.push('cry'),
    done: () => events.push('done'),
    delay: () => new Promise(r => setTimeout(r, 0)),
    cancelled: () => shown >= cancelAfter,
  });
  return events;
};

const FULL_PLAY = ['from', ...Array(8).fill('flicker'), 'to', 'cry', 'done'];

describe('evolution screen', () => {
  it('shows the old form, flickers, then settles on the new form with its cry', async () => {
    expect(await run(() => Promise.resolve())).toEqual(FULL_PLAY);
  });

  it.each([
    ['is missing', () => Promise.reject(new Error('404'))],
    ['never loads', () => new Promise(() => {})],
  ])('a sprite that %s does not stall it', async (_, load) => {
    expect(await run(load)).toEqual(FULL_PLAY);
  });

  it('a closed screen neither cries nor reports back', async () => {
    expect(await run(() => Promise.resolve(), 3)).toEqual(['from', 'flicker', 'flicker']);
  });

  it('reduced motion shows both forms without the flicker', () => {
    expect(evolutionFrames(true).map(f => [f.form, f.silhouette])).toEqual([['from', false], ['to', false]]);
  });

  it.each([false, true])('the timeline waits longer than the screen can run (reduced motion: %s)', reduced => {
    const longest = EVOLUTION_LOAD_CAP_MS + evolutionFrames(reduced).reduce((ms, f) => ms + f.ms, 0);
    expect(EVOLUTION_SCREEN_WAIT_MS).toBeGreaterThan(longest);
  });
});
