// The client-side analogue of the server's GenerationProfiles registry (GENERATION_PROFILE.md §7.2): maps the
// run's generation id (the wire string from RunPresentationRevealed, e.g. 'One') to its presentation.
// Components read this registry, never a hardcoded default, so a later generation's chrome is a registry
// entry — not an edit hunt. (§7.2 covers why the client needs both route state AND the server echo.)

import { hasBossNamePool } from '../battle/bossTrainer';
import type { StatBlock } from '../battle/timeline';
import { hasTypeIcon } from '../pages/mapGlyphs';
import { statusTag } from '../utils/format';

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

export interface GenerationPresentation {
  /** The wire id, matching the server's Generation enum member name. */
  id: string;
  /** The document-root theme key: `data-generation="<theme>"`, which per-gen CSS blocks key off (4b). */
  theme: string;
  levelUpRows: readonly LevelUpRow[];
  statusReplacesLevel: boolean;
  statusScreen: StatusScreen;
}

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
