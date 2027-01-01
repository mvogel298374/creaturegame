// The client-side analogue of the server's GenerationProfiles registry (GENERATION_PROFILE.md §7.2): maps the
// run's generation id (the wire string from RunPresentationRevealed, e.g. 'One') to its presentation.
// Components read this registry, never a hardcoded default, so a later generation's chrome is a registry
// entry — not an edit hunt. (§7.2 covers why the client needs both route state AND the server echo.)

import { hasBossNamePool } from '../battle/bossTrainer';
import type { Jingle } from '../battle/jingle';
import type { StatBlock } from '../battle/timeline';
import { hasTypeIcon } from '../pages/mapGlyphs';
import { statusTag } from '../utils/format';
import { GEN1_BADGES } from './gen1Badges';
import { GEN1_LEVEL_UP_JINGLE } from './gen1Jingle';
import { GEN1_TRAINERS } from './gen1Trainers';

export interface LevelUpRow {
  stat: keyof StatBlock;
  label: string;
}

export type StatusBlockId = 'picture' | 'vitals' | 'stats' | 'identity' | 'header' | 'moves';

export interface StatusPage {
  label: string;
  top: readonly StatusBlockId[];
  main: readonly StatusBlockId[];
}

export interface StatusScreen {
  pages: readonly StatusPage[];
  /** `stat` is the server's row label. */
  statRows: readonly { stat: string; label: string }[];
}

export interface StoryPicture {
  src: string;
  alt: string;
  enter: 'fade' | 'slide';
  /** Greyscale art whose white takes the paper colour. */
  ink?: boolean;
  flipped?: boolean;
  /** The species id whose cry plays as the picture arrives. */
  cry?: number;
}

export interface StoryScene {
  picture: StoryPicture;
  lines: readonly string[];
}

/** The Story intro's lines, in order; `{PLAYER}` and `{POKEMON}` are filled in. */
export interface ProfessorScript {
  name: string;
  portrait: StoryPicture;
  /** Shown from the name question to the end of `legend`. */
  playerPortrait: StoryPicture;
  intro: readonly StoryScene[];
  askName: string;
  legend: readonly string[];
  lab: readonly string[];
  choose: string;
  /** Keyed by species id. */
  offers: Readonly<Record<number, string>>;
  energetic: string;
  received: string;
}

export interface TrainerPicture {
  src: string;
  /** Pixels [x, y] missing from the figure's outline. */
  gaps?: readonly (readonly [number, number])[];
}

export interface TrainerFigure {
  name: string;
  picture: TrainerPicture;
}

/** Who stands for each trainer fight. `{TRAINER}` and `{POKEMON}` are filled in. */
export interface TrainerCast {
  classesByType: Readonly<Record<string, readonly TrainerFigure[]>>;
  /** For a place whose type has no list. */
  otherClasses: readonly TrainerFigure[];
  /** Keyed by the invented name (bossTrainer.ts). */
  bosses: Readonly<Record<string, TrainerFigure>>;
  /** Keyed by the server's Leader name. */
  leaders: Readonly<Record<string, TrainerFigure>>;
  wantsToFight: string;
  sentOut: string;
  /** `{ITEM}` is filled in too. */
  usedItem: string;
}

/** `{POKEMON}` is filled in. */
export interface PcScript {
  name: string;
  /** A newcomer sent there from a join offer. */
  transferred: string;
  stored: string;
  takenOut: string;
}

/** A square cut out of a picture, all in one unit. */
export interface PictureCrop {
  src: string;
  width: number;
  height: number;
  x: number;
  y: number;
  size: number;
}

export interface BadgeSlot {
  /** The server's badge id. */
  id: string;
  name: string;
  /** The server's Leader name. */
  leader: string;
  /** In place of the sheet's own. */
  face?: PictureCrop;
}

/** Every badge in gym order. */
export interface BadgeSet {
  /** One column of square cells: each slot's Leader, then its badge. */
  sheet: string;
  slots: readonly BadgeSlot[];
  /** `{PLAYER}` and `{BADGE}` are filled in. */
  received: string;
}

export interface GenerationPresentation {
  /** The wire id, matching the server's Generation enum member name. */
  id: string;
  /** The document-root theme key: `data-generation="<theme>"`, which per-gen CSS blocks key off (4b). */
  theme: string;
  levelUpRows: readonly LevelUpRow[];
  statusReplacesLevel: boolean;
  statusScreen: StatusScreen;
  professor: ProfessorScript;
  trainers: TrainerCast;
  /** How battle lines name the foe on the field; `{POKEMON}` is filled in. */
  foeName: string;
  pc: PcScript;
  /** Plays at each level gained and each move learned. */
  levelUpJingle: Jingle;
  badges: BadgeSet;
}

const OAK: StoryPicture = { src: '/sprites/story/oak.png', alt: 'OAK', enter: 'fade', ink: true };

// The registry. One real entry today; a new generation adds a line here (and its CSS block), nothing else.
const PRESENTATIONS: Record<string, GenerationPresentation> = {
  One: {
    id: 'One',
    theme: 'gen1',
    levelUpRows: [
      { stat: 'attack', label: 'ATTACK' },
      { stat: 'defense', label: 'DEFENSE' },
      { stat: 'speed', label: 'SPEED' },
      { stat: 'special', label: 'SPECIAL' },
    ],
    statusReplacesLevel: true,
    statusScreen: {
      pages: [
        { label: 'STATS', top: ['picture', 'vitals'], main: ['stats', 'identity'] },
        { label: 'MOVES', top: ['header'], main: ['moves'] },
      ],
      statRows: [
        { stat: 'HP', label: 'HP' },
        { stat: 'ATK', label: 'ATTACK' },
        { stat: 'DEF', label: 'DEFENSE' },
        { stat: 'SPD', label: 'SPEED' },
        { stat: 'SPC', label: 'SPECIAL' },
      ],
    },
    // pokered data/text/text_2.asm and text/OaksLab.asm, without the rival's lines.
    professor: {
      name: 'OAK',
      portrait: OAK,
      playerPortrait: { src: '/sprites/story/red.png', alt: 'You', enter: 'slide', ink: true },
      intro: [
        {
          picture: OAK,
          lines: [
            'Hello there! Welcome to the world of POKéMON!',
            'My name is OAK! People call me the POKéMON PROF!',
          ],
        },
        {
          // pokered plays Nidorina's cry (30) over Nidorino (33).
          picture: { src: '/sprites/front/33.png', alt: 'NIDORINO', enter: 'slide', flipped: true, cry: 30 },
          lines: [
            'This world is inhabited by creatures called POKéMON!',
            'For some people, POKéMON are pets. Others use them for fights.',
            'Myself...',
            'I study POKéMON as a profession.',
          ],
        },
      ],
      askName: 'First, what is your name?',
      legend: [
        'Right! So your name is {PLAYER}!',
        '{PLAYER}!',
        'Your very own POKéMON legend is about to unfold!',
        "A world of dreams and adventures with POKéMON awaits! Let's go!",
      ],
      lab: [
        'Here, {PLAYER}!',
        'There are 3 POKéMON here!',
        'Haha!',
        'They are inside the POKé BALLs.',
        'When I was young, I was a serious POKéMON trainer!',
      ],
      choose: 'In my old age, I have only 3 left, but you can have one! Choose!',
      offers: {
        4: 'So! You want the fire POKéMON, {POKEMON}?',
        7: 'So! You want the water POKéMON, {POKEMON}?',
        1: 'So! You want the plant POKéMON, {POKEMON}?',
      },
      energetic: 'This POKéMON is really energetic!',
      received: '{PLAYER} received a {POKEMON}!',
    },
    trainers: GEN1_TRAINERS,
    foeName: 'Enemy {POKEMON}', // pokered home/text.asm, EnemyText
    // pokered data/text, _ItemUseBallText07, _MonWasStoredText (without the box number) and _MonIsTakenOutText.
    pc: {
      name: "BILL's PC",
      transferred: "{POKEMON} was transferred to BILL's PC!",
      stored: '{POKEMON} was stored.',
      takenOut: '{POKEMON} is taken out. Got {POKEMON}.',
    },
    levelUpJingle: GEN1_LEVEL_UP_JINGLE,
    badges: GEN1_BADGES,
  },
};

// The default mirrors the server's parse boundary (GameController.ParseGeneration): a missing or
// unrecognised generation IS a Gen 1 run — the same value on both sides, or the theme could disagree
// with the content the run actually serves.
export const DEFAULT_GENERATION = 'One';

/** The presentation for a generation id, falling back to the default per the boundary contract above.
 *  The registry parameter exists for tests (proving the flow is registry-driven, not baked-in); runtime
 *  callers omit it. */
export function presentationFor(
  id: string | null | undefined,
  registry: Record<string, GenerationPresentation> = PRESENTATIONS,
): GenerationPresentation {
  return (id && registry[id]) || registry[DEFAULT_GENERATION];
}

export function statusTakesLevelSlot(status: string, presentation: GenerationPresentation): boolean {
  return presentation.statusReplacesLevel && statusTag(status) !== null;
}

/** Stamps the generation's theme onto the document root (`data-generation`), where the per-gen CSS
 *  override blocks (4b) pick it up. The root parameter exists for tests; runtime callers omit it. */
export function applyGenerationTheme(
  id: string | null | undefined,
  root: { setAttribute(name: string, value: string): void } = document.documentElement,
  registry?: Record<string, GenerationPresentation>,
): void {
  root.setAttribute('data-generation', presentationFor(id, registry).theme);
}

/** The rostered types the client has no bespoke assets for, measured against the delivered roster — the
 *  single source of truth for "which types exist this run" (GENERATION_PROFILE.md §7.2/§5(a)). Each asset
 *  table degrades gracefully for a type it lacks (generic name / the Normal glyph). */
export function missingTypeAssets(typeRoster: readonly string[]): {
  icons: string[];
  bossNames: string[];
} {
  return {
    icons: typeRoster.filter(t => !hasTypeIcon(t)),
    bossNames: typeRoster.filter(t => !hasBossNamePool(t)),
  };
}

/** Logs a console warning when the delivered roster names types the asset tables don't cover. Called
 *  once per run when the presentation echo arrives; returns the gaps so the caller (and tests) can see
 *  what was reported. */
export function warnOnMissingTypeAssets(typeRoster: readonly string[]): {
  icons: string[];
  bossNames: string[];
} {
  const gaps = missingTypeAssets(typeRoster);
  if (gaps.icons.length > 0 || gaps.bossNames.length > 0) {
    console.warn(
      '[generations] The run\'s type roster names types without client assets ' +
        `(they degrade to generic fallbacks) — icons: [${gaps.icons.join(', ')}], ` +
        `boss name pools: [${gaps.bossNames.join(', ')}]`,
    );
  }
  return gaps;
}
