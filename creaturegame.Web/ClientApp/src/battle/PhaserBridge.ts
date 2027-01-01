import mitt from 'mitt';
import { E2E } from '../testEnv';
import type { TrainerPicture } from '../generations/presentation';
import type { Jingle } from './jingle';

type BridgeEvents = {
  // React → Phaser
  playMoveAnimation: { attackerSide: 'player' | 'enemy'; targetSide: 'player' | 'enemy' };
  playHitSound: { isCrit: boolean };
  playFaintAnimation: { side: 'player' | 'enemy' };
  // Hit reaction: a quick horizontal jolt on the sprite that just took damage (fire-and-forget; not awaited).
  playDamageShake: { side: 'player' | 'enemy' };
  // Fly or Dig's charge turn takes the sprite off the field (awaited); returnToField brings it back, if it is away.
  leaveField: { side: 'player' | 'enemy'; to: 'Flying' | 'Underground' };
  returnToField: { side: 'player' | 'enemy' };
  playStatusSound: void;
  playStatArrow: { side: 'player' | 'enemy'; direction: 'up' | 'down'; count: 1 | 2 };
  playLevelUpSound: Jingle;
  playMoveLearnedSound: Jingle;
  // A new wild enemy for the next encounter in the chain — load + slide in the sprite.
  spawnEnemy: { enemySpeciesId: number };
  // A trainer takes the foe's spot before their Pokémon comes in; dismissTrainer sends them off.
  showTrainer: { picture: TrainerPicture | null };
  dismissTrainer: void;
  // Transform (Ditto/Mew): morph the named side's sprite to the copied species (player → back sprite,
  // enemy → front sprite).
  transformSprite: { side: 'player' | 'enemy'; speciesId: number };
  // Revert the player sprite to its true species after a battle ends — Transform is undone at battle end,
  // and the player sprite (unlike the enemy's) isn't otherwise reset across the endless chain.
  resetPlayerSprite: void;
  // Forced faint-switch (Stage 3): swap the player sprite to a bench member sent in after the active one fainted
  // (slide the new back sprite in), and make it the new "true" species so a later resetPlayerSprite keeps it.
  swapPlayerCreature: { speciesId: number };
  // Silent swap to the evolved species while the evolution screen covers the field.
  evolvePlayerSprite: { toSpeciesId: number };
  // Phaser → React
  entryComplete: void;
  animationComplete: void;
  // React → timeline: the evolution screen has played out.
  evolutionScreenComplete: void;
};

export const bridge = mitt<BridgeEvents>();

// E2E seam: expose the bridge and record every emitted event (with a timestamp)
// on window so Playwright can assert animation ordering — e.g. that playHitSound
// follows playMoveAnimation — without depending on wall-clock timing. No-op in prod.
if (E2E && typeof window !== 'undefined') {
  const w = window as unknown as { __cgBridge?: typeof bridge; __cgEvents?: { name: string; t: number }[] };
  w.__cgBridge = bridge;
  w.__cgEvents = [];
  bridge.on('*', (type) => w.__cgEvents!.push({ name: String(type), t: Math.round(performance.now()) }));
}
