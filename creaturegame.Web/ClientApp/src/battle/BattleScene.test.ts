import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

// Phaser needs a browser, so it is a stand-in here (exception by Mo, 2026-12-29); the scene is the real one.
vi.mock('phaser', () => {
  class Sprite {
    visible = true;
    destroyed = false;
    y = 0;
    scale = 1;
    constructor(public x: number, y: number, public key: string) { this.y = y; }
    setVisible(v: boolean) { this.visible = v; return this; }
    setScale(s: number) { this.scale = s; return this; }
    setTexture(key: string) { this.key = key; return this; }
    setPosition(x: number, y: number) { this.x = x; this.y = y; return this; }
    destroy() { this.destroyed = true; }
  }
  class Scene {
    sprites: Sprite[] = [];
    running: { targets: unknown; x?: number; onComplete?: () => void }[] = [];
    listeners: Record<string, () => void> = {};
    loaded = new Set<string>();
    scale = { width: 1000, height: 500, on: () => {}, off: () => {} };
    add = { image: (x: number, y: number, key: string) => { const s = new Sprite(x, y, key); this.sprites.push(s); return s; } };
    tweens = {
      add: (t: Scene['running'][number]) => { this.running.push(t); return { stop() {}, pause() {}, resume() {} }; },
      killTweensOf: (s: unknown) => { this.running = this.running.filter(t => t.targets !== s); },
    };
    time = {};
    cache = { audio: { exists: () => true } };
    events = { once: (name: string, fn: () => void, ctx: unknown) => { this.listeners[name] = fn.bind(ctx); } };
    textures = {
      exists: (key: string) => this.loaded.has(key),
      addCanvas: (key: string) => { this.loaded.add(key); return { setFilter() {} }; },
    };
  }
  return {
    default: {
      Scene,
      Scale: { Events: { RESIZE: 'resize' } },
      Scenes: { Events: { SHUTDOWN: 'shutdown', DESTROY: 'destroy' } },
      Textures: { FilterMode: { NEAREST: 1 } },
    },
  };
});

import { BattleScene } from './BattleScene';
import { bridge } from './PhaserBridge';

interface FakeSprite { scale: number; x: number; y: number; key: string; visible: boolean; destroyed: boolean }
interface FakeScene {
  sprites: FakeSprite[];
  running: { targets: unknown; x?: number; onComplete?: () => void }[];
  listeners: Record<string, () => void>;
  scale: { width: number; height: number };
  onResize: () => void;
}

const BROCK = '/brock.png';
const REST = 0.68; // the foe's spot, as a share of the width

let decodes: { resolve: () => void; reject: (e: Error) => void }[];
let reduced: boolean;
let scene: FakeScene;

const settle = () => new Promise<void>(r => setTimeout(r, 0));
const show = () => bridge.emit('showTrainer', { picture: { src: BROCK } });
const pictureArrives = async () => { decodes.at(-1)!.resolve(); await settle(); };
const foe = () => scene.sprites.find(s => s.key === 'enemy')!;
const trainer = () => scene.sprites.find(s => s.key === BROCK && !s.destroyed);
const slide = () => scene.running.find(t => t.targets === trainer());

beforeEach(() => {
  decodes = [];
  reduced = false;
  vi.stubGlobal('window', { matchMedia: () => ({ matches: reduced }) });
  vi.stubGlobal('Image', class {
    src = '';
    naturalWidth = 1;
    naturalHeight = 1;
    decode = () => new Promise<void>((resolve, reject) => decodes.push({ resolve, reject }));
  });
  vi.stubGlobal('document', {
    createElement: () => ({
      getContext: () => ({
        drawImage() {}, putImageData() {}, getImageData: () => ({ data: new Uint8ClampedArray(4) }),
      }),
    }),
  });
  const real = new BattleScene();
  real.init({ playerSpeciesId: 1, enemySpeciesId: 4 });
  real.create();
  scene = real as unknown as FakeScene;
});

afterEach(() => {
  scene.listeners.shutdown();
  vi.unstubAllGlobals();
});

describe('an evolution on the field', () => {
  it('swaps the sprite at once, with no animation or signal of its own', () => {
    const signal = vi.fn();
    bridge.on('animationComplete', signal);
    const player = scene.sprites.find(s => s.key === 'player')!;
    const running = scene.running.length;
    (scene as unknown as { loaded: Set<string> }).loaded.add('back-2');

    bridge.emit('evolvePlayerSprite', { toSpeciesId: 2 });

    expect(player.key).toBe('back-2');
    expect(scene.running).toHaveLength(running);
    expect(signal).not.toHaveBeenCalled();
    bridge.off('animationComplete', signal);
  });
});

describe('the trainer on screen', () => {
  it('slides into the foe\'s spot, then off to the right and away', async () => {
    show();
    await pictureArrives();
    expect(foe().visible).toBe(false);
    expect(slide()!.x).toBeCloseTo(1000 * REST);

    const leaving = trainer()!;
    const size = leaving.scale * 56;
    expect(size / scene.scale.height).toBeGreaterThan(0.4);
    expect(size / scene.scale.height).toBeLessThan(0.6);
    expect(leaving.x - size / 2).toBeGreaterThanOrEqual(1000);
    bridge.emit('dismissTrainer', undefined);
    const exit = scene.running.find(t => t.targets === leaving)!;
    expect(exit.x! - size / 2).toBeGreaterThanOrEqual(1000);
    exit.onComplete!();
    expect(leaving.destroyed).toBe(true);
  });

  it('never appears when the picture arrives after they were sent off', async () => {
    show();
    bridge.emit('dismissTrainer', undefined);
    await pictureArrives();
    expect(trainer()).toBeUndefined();
  });

  it('never appears when the scene closes while the picture loads', async () => {
    show();
    scene.listeners.shutdown();
    await pictureArrives();
    expect(trainer()).toBeUndefined();
  });

  it('is skipped when the picture is missing, with the foe still hidden', async () => {
    show();
    decodes.at(-1)!.reject(new Error('404'));
    await settle();
    expect(trainer()).toBeUndefined();
    expect(foe().visible).toBe(false);
  });

  it('jumps to the new rest spot when the window is resized mid-slide', async () => {
    show();
    await pictureArrives();
    scene.scale.width = 600;
    scene.onResize();
    expect(slide()).toBeUndefined();
    expect(trainer()!.x).toBeCloseTo(600 * REST);
  });

  it('appears and goes without sliding under reduced motion', async () => {
    reduced = true;
    show();
    await pictureArrives();
    expect(slide()).toBeUndefined();
    expect(trainer()!.x).toBeCloseTo(1000 * REST);
    bridge.emit('dismissTrainer', undefined);
    expect(trainer()).toBeUndefined();
  });
});
