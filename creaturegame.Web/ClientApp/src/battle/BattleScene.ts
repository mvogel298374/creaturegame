import Phaser from 'phaser';
import { bridge } from './PhaserBridge';
import * as Audio from './AudioEngine';
import { E2E } from '../testEnv';
import type { TrainerPicture } from '../generations/presentation';
import type { Jingle } from './jingle';
import { STAT_ARROW_MS, TRAINER_SLIDE_MS } from './timeline';
import { loadTrainerPicture } from './trainerPicture';

const TRAINER_PX = 56;
const SPRITE_PX = 96;
const ARROW_PX = 32;
const ARROW_UP = [16, 0, 32, 16, 22, 16, 22, 32, 10, 32, 10, 16, 0, 16];
const ARROW_COLOUR = { up: 0xe53935, down: 0x1e88e5 };
const reducedMotion = () => window.matchMedia('(prefers-reduced-motion: reduce)').matches;

export class BattleScene extends Phaser.Scene {
  private playerSprite!: Phaser.GameObjects.Image;
  private enemySprite!: Phaser.GameObjects.Image;
  private playerIdleTween!: Phaser.Tweens.Tween;
  private enemyIdleTween!: Phaser.Tweens.Tween;
  private playerSpeciesId = 1;
  private enemySpeciesId = 1;
  private playerTrueSpeciesId = 1; // the player's real species, restored after a Transform reverts
  private initialPlayerSpeciesId = 1; // the species loaded under the 'player' texture key (pre-evolution)

  // Kept so we can remove exactly these listeners on teardown — Phaser never
  // calls a method named destroy(), so listeners must be cleaned up via the
  // scene's SHUTDOWN/DESTROY events or they leak across remounts (HMR, StrictMode).
  private onMoveAnim   = (e: { attackerSide: 'player' | 'enemy'; targetSide: 'player' | 'enemy' }) =>
    this.playMoveAnimation(e.attackerSide, e.targetSide);
  private onFaintAnim  = (e: { side: 'player' | 'enemy' }) => this.playFaintAnimation(e.side);
  private onDamageShake = (e: { side: 'player' | 'enemy' }) => this.shakeSprite(e.side);
  private onLeaveField  = (e: { side: 'player' | 'enemy'; to: 'Flying' | 'Underground' }) =>
    this.leaveField(e.side, e.to);
  private onReturnToField = (e: { side: 'player' | 'enemy' }) => this.show(e.side);
  private onHitSound    = (e: { isCrit: boolean }) => (e.isCrit ? Audio.playHitCrit() : Audio.playHit());
  private onStatusSound = () => Audio.playStatusApplied();
  private onStatArrow = (e: { side: 'player' | 'enemy'; direction: 'up' | 'down'; count: 1 | 2 }) =>
    this.playStatArrow(e.side, e.direction, e.count);
  private onJingle = (jingle: Jingle) => Audio.playJingle(jingle);
  private onSpawnEnemy  = (e: { enemySpeciesId: number }) => this.spawnEnemy(e.enemySpeciesId);
  private onShowTrainer = (e: { picture: TrainerPicture | null }) => { void this.showTrainer(e.picture); };
  private onDismissTrainer = () => this.dismissTrainer();
  private onTransformSprite = (e: { side: 'player' | 'enemy'; speciesId: number }) =>
    this.transformSprite(e.side, e.speciesId);
  private onResetPlayerSprite = () => this.resetPlayerSprite();
  private onSwapPlayer = (e: { speciesId: number }) => this.swapPlayerCreature(e.speciesId);
  private onEvolve = (e: { toSpeciesId: number }) => this.evolvePlayerSprite(e.toSpeciesId);
  private onResize = () => this.relayout();

  // True only while a sprite sits idle at its rest spot — a browser resize re-lays out resting sprites only,
  // so it never fights an in-flight slide-in/lunge/faint tween.
  private playerRested = false;
  private enemyRested = false;
  // Set when a resize skipped a sprite mid-tween; the tween's end re-seats it at the new rest spot.
  private playerStale = false;
  private enemyStale = false;
  // Cancels the side's exit while its tween still runs, so a late finish can't hide a returned sprite.
  private cancelExit: Partial<Record<'player' | 'enemy', () => void>> = {};

  private trainerSprite?: Phaser.GameObjects.Image;
  // The picture the current intro waits for; cleared once the trainer is sent off, so a late load shows nothing.
  private awaitedTrainer: string | null = null;

  constructor() {
    super({ key: 'BattleScene' });
  }

  init(data: { playerSpeciesId: number; enemySpeciesId: number }) {
    this.playerSpeciesId = data.playerSpeciesId;
    this.playerTrueSpeciesId = data.playerSpeciesId;
    this.initialPlayerSpeciesId = data.playerSpeciesId;
    this.enemySpeciesId = data.enemySpeciesId;
  }

  preload() {
    this.load.image('player', `/sprites/back/${this.playerSpeciesId}.png`);
    this.load.image('enemy', `/sprites/front/${this.enemySpeciesId}.png`);

    // A missing OGG fails silently; playCry falls back to the synth (SPRITE_PRESENTATION.md §1.6).
    this.queueCry(this.playerSpeciesId);
    this.queueCry(this.enemySpeciesId);
  }

  // Per-species cry texture/audio key.
  private cryKey(speciesId: number) {
    return `cry-${speciesId}`;
  }

  // Queue a species' OGG cry for loading if it isn't already cached. The caller owns load.start()/COMPLETE;
  // for preload the scene's boot loader runs it. Idempotent — re-queuing an existing key is skipped.
  private queueCry(speciesId: number) {
    const key = this.cryKey(speciesId);
    if (!this.cache.audio.exists(key))
      this.load.audio(key, `/audio/cries/${speciesId}.ogg`);
  }

  create() {
    const W = this.scale.width;

    // E2E: run all tweens and timers (entry slide, the 1.8s cry pause, lunges,
    // faint) much faster so battles play through quickly under test.
    if (E2E) { this.tweens.timeScale = 8; this.time.timeScale = 8; }

    const { enemyRestX, enemyRestY, playerRestY, enemyScale, playerScale } = this.layout();

    this.enemySprite = this.add.image(W + 120, enemyRestY, 'enemy').setScale(enemyScale);
    this.playerSprite = this.add.image(-120, playerRestY, 'player').setScale(playerScale);
    this.scale.on(Phaser.Scale.Events.RESIZE, this.onResize);

    bridge.on('playMoveAnimation', this.onMoveAnim);
    bridge.on('playFaintAnimation', this.onFaintAnim);
    bridge.on('playDamageShake', this.onDamageShake);
    bridge.on('leaveField', this.onLeaveField);
    bridge.on('returnToField', this.onReturnToField);
    bridge.on('playHitSound', this.onHitSound);
    bridge.on('playStatusSound', this.onStatusSound);
    bridge.on('playStatArrow', this.onStatArrow);
    bridge.on('playLevelUpSound', this.onJingle);
    bridge.on('playMoveLearnedSound', this.onJingle);
    bridge.on('spawnEnemy', this.onSpawnEnemy);
    bridge.on('showTrainer', this.onShowTrainer);
    bridge.on('dismissTrainer', this.onDismissTrainer);
    bridge.on('transformSprite', this.onTransformSprite);
    bridge.on('resetPlayerSprite', this.onResetPlayerSprite);
    bridge.on('swapPlayerCreature', this.onSwapPlayer);
    bridge.on('evolvePlayerSprite', this.onEvolve);

    // A bridge listener firing on a destroyed scene throws and freezes the battle queue — teardown() removes
    // them on both events so a leftover listener can't hit that.
    this.events.once(Phaser.Scenes.Events.SHUTDOWN, this.teardown, this);
    this.events.once(Phaser.Scenes.Events.DESTROY, this.teardown, this);

    this.playEntryAnimation(enemyRestX);
  }

  // Rest spots + sprite scales for the current canvas size. Scaled off 96×96 source sprites, capped so large
  // species don't overrun the canvas (SPRITE_PRESENTATION.md §1.3).
  private layout() {
    const W = this.scale.width;
    const H = this.scale.height;
    return {
      enemyRestX: W * 0.68,
      enemyRestY: H * 0.3,
      playerRestX: W * 0.28,
      playerRestY: H * 0.65,
      enemyScale: Math.min(2.5, (H * 0.22) / 96),
      playerScale: Math.min(3.0, (H * 0.28) / 96),
    };
  }

  // Canvas resized (the Phaser RESIZE scale mode): rescale every sprite and re-seat any that are at rest.
  // Idle bobs are relative tweens that remember their start y, so they're restarted from the new rest spot.
  private relayout() {
    if (!this.playerSprite || !this.enemySprite) return;
    const l = this.layout();
    this.enemySprite.setScale(l.enemyScale);
    this.playerSprite.setScale(l.playerScale);
    if (this.trainerSprite) {
      this.tweens.killTweensOf(this.trainerSprite); // a slide would end at the old spot
      this.trainerSprite.setScale(this.trainerScale()).setPosition(l.enemyRestX, l.enemyRestY);
    }
    if (this.enemyRested) this.reseat('enemy');
    else this.enemyStale = true;
    if (this.playerRested) this.reseat('player');
    else this.playerStale = true;
  }

  private snap(side: 'player' | 'enemy') {
    const l = this.layout();
    if (side === 'player') {
      this.playerStale = false;
      this.playerSprite.setPosition(l.playerRestX, l.playerRestY);
    } else {
      this.enemyStale = false;
      this.enemySprite.setPosition(l.enemyRestX, l.enemyRestY);
    }
  }

  private reseat(side: 'player' | 'enemy') {
    if (side === 'player') {
      this.playerIdleTween?.stop();
      this.snap('player');
      this.playerIdleTween = this.bob(this.playerSprite);
    } else {
      this.enemyIdleTween?.stop();
      this.snap('enemy');
      this.enemyIdleTween = this.bob(this.enemySprite);
    }
  }

  private sprite(side: 'player' | 'enemy') {
    return side === 'player' ? this.playerSprite : this.enemySprite;
  }

  private isRested(side: 'player' | 'enemy') {
    return side === 'player' ? this.playerRested : this.enemyRested;
  }

  private setRested(side: 'player' | 'enemy', rested: boolean) {
    if (side === 'player') this.playerRested = rested;
    else this.enemyRested = rested;
  }

  private isStale(side: 'player' | 'enemy') {
    return side === 'player' ? this.playerStale : this.enemyStale;
  }

  private bob(sprite: Phaser.GameObjects.Image, delay = 0) {
    return this.tweens.add({
      targets: sprite,
      y: `-=5`,
      yoyo: true,
      repeat: -1,
      duration: 700,
      ease: 'Sine.easeInOut',
      delay,
    });
  }

  private playCry(who: 'player' | 'enemy', detune = 0) {
    const id = who === 'player' ? this.playerSpeciesId : this.enemySpeciesId;
    const key = this.cryKey(id);
    if (this.cache.audio.exists(key)) {
      // Scaled explicitly by the master volume — a separate pipeline from AudioEngine (SPRITE_PRESENTATION.md §1.6).
      this.sound.play(key, { volume: 0.7 * Audio.getMasterVolume(), detune });
    } else {
      Audio.playCry(id); // synth fallback
    }
  }

  private playEntryAnimation(enemyRestX: number) {
    this.tweens.add({
      targets: this.enemySprite,
      x: enemyRestX,
      duration: 400,
      ease: 'Cubic.easeOut',
      onComplete: () => {
        this.playCry('enemy');
        this.enemyRested = true;
        if (this.enemyStale) this.snap('enemy');
        // Pause after enemy cry before player enters
        this.time.delayedCall(1800, () => {
          this.playerStale = false;
          const { playerRestX, playerRestY } = this.layout();
          this.playerSprite.y = playerRestY;
          this.tweens.add({
            targets: this.playerSprite,
            x: playerRestX,
            duration: 400,
            ease: 'Cubic.easeOut',
            onComplete: () => {
              this.playCry('player');
              this.playerRested = true;
              if (this.playerStale) this.snap('player');
              this.startIdleTweens();
              bridge.emit('entryComplete', undefined);
            },
          });
        });
      },
    });
  }

  private startIdleTweens() {
    this.enemyIdleTween?.stop();
    this.snap('enemy');
    this.enemyIdleTween = this.bob(this.enemySprite);
    this.playerIdleTween = this.bob(this.playerSprite, 200);
  }

  private playMoveAnimation(attackerSide: 'player' | 'enemy', targetSide: 'player' | 'enemy') {
    const attacker = attackerSide === 'player' ? this.playerSprite : this.enemySprite;
    const target   = targetSide   === 'player' ? this.playerSprite : this.enemySprite;
    const attackerIdle = attackerSide === 'player' ? this.playerIdleTween : this.enemyIdleTween;

    const lunge  = attackerSide === 'player' ? 50 : -50;
    const originX = attacker.x;

    const wasRested = this.isRested(attackerSide);
    attackerIdle?.pause();
    this.setRested(attackerSide, false);

    this.tweens.add({
      targets: attacker,
      x: originX + lunge,
      duration: 150,
      ease: 'Cubic.easeIn',
      onComplete: () => {
        target.setTint(0xffffff);
        this.time.delayedCall(80, () => target.clearTint());

        this.tweens.add({
          targets: attacker,
          x: originX,
          duration: 200,
          ease: 'Cubic.easeOut',
          onComplete: () => {
            if (wasRested) {
              this.setRested(attackerSide, true);
              if (this.isStale(attackerSide)) this.reseat(attackerSide);
              else attackerIdle?.resume();
            }
            bridge.emit('animationComplete', undefined);
          },
        });
      },
    });
  }

  private playFaintAnimation(side: 'player' | 'enemy') {
    const sprite = side === 'player' ? this.playerSprite : this.enemySprite;
    const idle   = side === 'player' ? this.playerIdleTween : this.enemyIdleTween;

    idle?.pause();
    if (side === 'player') this.playerRested = false;
    else this.enemyRested = false;
    // Play cry at lower pitch (–600 cents = one octave down) for the faint
    this.playCry(side, -600);

    this.tweens.add({
      targets: sprite,
      y: sprite.y + 80,
      alpha: 0,
      duration: 500,
      ease: 'Cubic.easeIn',
      onComplete: () => {
        bridge.emit('animationComplete', undefined);
      },
    });
  }

  // Fly squashes to nothing, Dig sinks into the ground (SPRITE_PRESENTATION.md §1.3).
  private leaveField(side: 'player' | 'enemy', to: 'Flying' | 'Underground') {
    const sprite = this.sprite(side);
    const idle = side === 'player' ? this.playerIdleTween : this.enemyIdleTween;
    const wasRested = this.isRested(side);
    const startY = sprite.y;
    idle?.pause();
    this.setRested(side, false);

    const restore = () => {
      delete this.cancelExit[side];
      sprite.setCrop();
      sprite.scaleX = sprite.scaleY;
      sprite.y = startY;
      if (!wasRested) return;
      this.setRested(side, true);
      if (this.isStale(side)) this.reseat(side);
      else idle?.resume();
    };

    const exit = this.tweens.addCounter({
      from: 0,
      to: 1,
      duration: 350,
      ease: 'Cubic.easeIn',
      onUpdate: tween => {
        const gone = tween.getValue() ?? 1;
        if (to === 'Flying') {
          sprite.scaleX = sprite.scaleY * (1 - gone);
        } else {
          sprite.y = startY + sprite.displayHeight * gone;
          sprite.setCrop(0, 0, sprite.width, sprite.height * (1 - gone));
        }
      },
      onComplete: () => {
        sprite.setVisible(false);
        restore();
        bridge.emit('animationComplete', undefined);
      },
    });
    this.cancelExit[side] = () => {
      exit.stop();
      restore();
    };
  }

  private show(side: 'player' | 'enemy') {
    this.cancelExit[side]?.();
    this.sprite(side).setVisible(true);
  }

  // Fire-and-forget hit jolt, directional (away from the attacker); x-only so it doesn't fight the y idle bob.
  private shakeSprite(side: 'player' | 'enemy') {
    const sprite = side === 'player' ? this.playerSprite : this.enemySprite;
    const originX = sprite.x;
    const amp = side === 'player' ? -8 : 8;
    this.tweens.add({
      targets: sprite,
      x: originX + amp,
      duration: 45,
      ease: 'Sine.easeInOut',
      yoyo: true,
      repeat: 2,
      onComplete: () => {
        const l = this.layout();
        sprite.x = this.isRested(side) ? (side === 'player' ? l.playerRestX : l.enemyRestX) : originX;
      },
    });
  }

  // Placed by the rest spot, not the sprite, which may be off the field (SPRITE_PRESENTATION.md §1.8).
  private playStatArrow(side: 'player' | 'enemy', direction: 'up' | 'down', count: 1 | 2) {
    Audio.playStatChange(direction);
    const l = this.layout();
    const [x, y, spriteScale] =
      side === 'player' ? [l.playerRestX, l.playerRestY, l.playerScale] : [l.enemyRestX, l.enemyRestY, l.enemyScale];
    const size = SPRITE_PX * spriteScale * 0.45;
    const travel = direction === 'up' ? -size : size;
    const still = reducedMotion();
    const arrows = Array.from({ length: count }, (_, i) =>
      this.add
        .polygon(x + (i - (count - 1) / 2) * size * 1.1, still ? y : y - travel / 2, ARROW_UP, ARROW_COLOUR[direction])
        .setStrokeStyle(2, 0xffffff)
        .setScale(size / ARROW_PX)
        .setAngle(direction === 'up' ? 0 : 180),
    );
    this.tweens.add({
      targets: arrows,
      ...(still ? {} : { y: y + travel / 2 }),
      alpha: { value: 0, ease: 'Cubic.easeIn' },
      duration: STAT_ARROW_MS,
      ease: 'Sine.easeOut',
      onComplete: () => arrows.forEach(a => a.destroy()),
    });
  }

  // A new wild enemy for the next encounter — load on demand + slide in (SPRITE_PRESENTATION.md §1.3).
  private spawnEnemy(enemySpeciesId: number) {
    this.enemySpeciesId = enemySpeciesId;
    const spriteKey = `enemy-${enemySpeciesId}`;

    const reveal = () => {
      const W = this.scale.width;
      const { enemyRestX, enemyRestY, enemyScale } = this.layout();

      this.show('enemy');
      this.enemyIdleTween?.stop();
      this.enemySprite.setScale(enemyScale);
      this.enemySprite.setTexture(spriteKey);
      this.enemySprite.setAlpha(1).setPosition(W + 120, enemyRestY);
      this.enemyRested = false;
      this.enemyStale = false;

      this.tweens.add({
        targets: this.enemySprite,
        x: enemyRestX,
        duration: 400,
        ease: 'Cubic.easeOut',
        onComplete: () => {
          this.playCry('enemy');
          this.enemyRested = true;
          if (this.enemyStale) this.snap('enemy');
          this.enemyIdleTween = this.bob(this.enemySprite);
        },
      });
    };

    const cryKey = this.cryKey(enemySpeciesId);
    if (this.textures.exists(spriteKey) && this.cache.audio.exists(cryKey)) {
      reveal();
    } else {
      if (!this.textures.exists(spriteKey))
        this.load.image(spriteKey, `/sprites/front/${enemySpeciesId}.png`);
      this.queueCry(enemySpeciesId);
      this.load.once(Phaser.Loader.Events.COMPLETE, reveal);
      this.load.start();
    }
  }

  // About half the field's height, in whole steps so the pixels stay even.
  private trainerScale() {
    return Math.max(1, Math.round((this.scale.height * 0.5) / TRAINER_PX));
  }

  private trainerOffstageX() {
    return this.scale.width + TRAINER_PX * this.trainerScale();
  }

  // Loads outside Phaser's loader, so a slow picture can't hold up the foe's sprite.
  private async showTrainer(picture: TrainerPicture | null) {
    this.enemySprite.setVisible(false);
    if (!picture) return;
    const { src } = picture;
    this.awaitedTrainer = src;
    if (!this.textures.exists(src)) {
      const figure = await loadTrainerPicture(picture);
      if (this.awaitedTrainer !== src || !figure) return;
      this.textures.addCanvas(src, figure)?.setFilter(Phaser.Textures.FilterMode.NEAREST);
    }
    const { enemyRestX, enemyRestY } = this.layout();
    const still = reducedMotion();
    this.trainerSprite?.destroy();
    this.trainerSprite = this.add
      .image(still ? enemyRestX : this.trainerOffstageX(), enemyRestY, src)
      .setScale(this.trainerScale());
    if (!still)
      this.tweens.add({ targets: this.trainerSprite, x: enemyRestX, duration: TRAINER_SLIDE_MS, ease: 'Cubic.easeOut' });
  }

  private dismissTrainer() {
    this.awaitedTrainer = null;
    const leaving = this.trainerSprite;
    this.trainerSprite = undefined;
    if (!leaving) return;
    this.tweens.killTweensOf(leaving);
    if (reducedMotion()) {
      leaving.destroy();
      return;
    }
    this.tweens.add({
      targets: leaving,
      x: this.trainerOffstageX(),
      duration: TRAINER_SLIDE_MS,
      ease: 'Cubic.easeIn',
      onComplete: () => leaving.destroy(),
    });
  }

  // Transform (Ditto/Mew): morph in place, no slide-in — temporary, so only playerSpeciesId updates, not
  // playerTrueSpeciesId (SPRITE_PRESENTATION.md §1.3 "True-species tracking").
  private transformSprite(side: 'player' | 'enemy', speciesId: number) {
    const dir = side === 'player' ? 'back' : 'front';
    const key = `${dir}-${speciesId}`;
    const sprite = side === 'player' ? this.playerSprite : this.enemySprite;
    if (side === 'player') this.playerSpeciesId = speciesId;
    else this.enemySpeciesId = speciesId;

    const morph = () => {
      const baseSx = sprite.scaleX;
      const baseSy = sprite.scaleY;
      sprite.setTexture(key);
      // A brief scale pulse as the morph cue.
      this.tweens.add({
        targets: sprite,
        scaleX: baseSx * 1.12,
        scaleY: baseSy * 1.12,
        duration: 130,
        yoyo: true,
        ease: 'Sine.easeInOut',
      });
    };

    const cryKey = this.cryKey(speciesId);
    if (this.textures.exists(key) && this.cache.audio.exists(cryKey)) {
      morph();
    } else {
      if (!this.textures.exists(key)) this.load.image(key, `/sprites/${dir}/${speciesId}.png`);
      this.queueCry(speciesId); // so a faint after Transform cries as the copied species
      this.load.once(Phaser.Loader.Events.COMPLETE, morph);
      this.load.start();
    }
  }

  // Silent: the evolution screen covers the field and plays the cry (SPRITE_PRESENTATION.md §1.3).
  private evolvePlayerSprite(toSpeciesId: number) {
    this.playerSpeciesId = toSpeciesId;
    this.playerTrueSpeciesId = toSpeciesId;
    const key = `back-${toSpeciesId}`;

    const swap = () => {
      if (this.playerSpeciesId === toSpeciesId && this.textures.exists(key)) this.playerSprite.setTexture(key);
    };

    if (this.textures.exists(key) && this.cache.audio.exists(this.cryKey(toSpeciesId))) {
      swap();
    } else {
      if (!this.textures.exists(key)) this.load.image(key, `/sprites/back/${toSpeciesId}.png`);
      this.queueCry(toSpeciesId); // so a later faint cries as the evolved species
      this.load.once(Phaser.Loader.Events.COMPLETE, swap);
      this.load.start();
    }
  }

  // Forced faint-switch / voluntary switch: slides the incoming species' back sprite in, mirroring spawnEnemy
  // for the player side. A real creature change like evolution — updates both tracked species ids
  // (SPRITE_PRESENTATION.md §1.3). Fire-and-forget: the timeline paces the beat with its own waits.
  private swapPlayerCreature(speciesId: number) {
    this.playerSpeciesId = speciesId;
    this.playerTrueSpeciesId = speciesId;
    const key = `back-${speciesId}`;

    const reveal = () => {
      const { playerRestX, playerRestY, playerScale } = this.layout();

      this.show('player');
      this.playerIdleTween?.stop();
      this.playerSprite.setScale(playerScale);
      this.playerRested = false;
      this.playerStale = false;
      this.playerSprite.setTexture(key);
      this.playerSprite.setAlpha(1).setPosition(-120, playerRestY);

      this.tweens.add({
        targets: this.playerSprite,
        x: playerRestX,
        duration: 400,
        ease: 'Cubic.easeOut',
        onComplete: () => {
          this.playCry('player');
          this.playerRested = true;
          if (this.playerStale) this.snap('player');
          this.playerIdleTween = this.bob(this.playerSprite);
        },
      });
    };

    const cryKey = this.cryKey(speciesId);
    if (this.textures.exists(key) && this.cache.audio.exists(cryKey)) {
      reveal();
    } else {
      if (!this.textures.exists(key)) this.load.image(key, `/sprites/back/${speciesId}.png`);
      this.queueCry(speciesId);
      this.load.once(Phaser.Loader.Events.COMPLETE, reveal);
      this.load.start();
    }
  }

  // Reverts to the true species at battle end — key choice explained in SPRITE_PRESENTATION.md §1.3.
  private resetPlayerSprite() {
    this.playerSpeciesId = this.playerTrueSpeciesId;
    const key =
      this.playerTrueSpeciesId === this.initialPlayerSpeciesId
        ? 'player'
        : `back-${this.playerTrueSpeciesId}`;
    this.playerSprite.setTexture(key);
    this.show('player');
  }

  private teardown() {
    this.scale.off(Phaser.Scale.Events.RESIZE, this.onResize);
    bridge.off('playMoveAnimation', this.onMoveAnim);
    bridge.off('playFaintAnimation', this.onFaintAnim);
    bridge.off('playDamageShake', this.onDamageShake);
    bridge.off('leaveField', this.onLeaveField);
    bridge.off('returnToField', this.onReturnToField);
    bridge.off('playHitSound', this.onHitSound);
    bridge.off('playStatusSound', this.onStatusSound);
    bridge.off('playStatArrow', this.onStatArrow);
    bridge.off('playLevelUpSound', this.onJingle);
    bridge.off('playMoveLearnedSound', this.onJingle);
    bridge.off('spawnEnemy', this.onSpawnEnemy);
    bridge.off('showTrainer', this.onShowTrainer);
    bridge.off('dismissTrainer', this.onDismissTrainer);
    this.awaitedTrainer = null;
    bridge.off('transformSprite', this.onTransformSprite);
    bridge.off('resetPlayerSprite', this.onResetPlayerSprite);
    bridge.off('swapPlayerCreature', this.onSwapPlayer);
    bridge.off('evolvePlayerSprite', this.onEvolve);
  }
}
