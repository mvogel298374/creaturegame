/** One note, or a rest when `hz` is absent. */
export interface JingleNote {
  ms: number;
  hz?: number;
  /** 0 to 1. */
  volume?: number;
  /** How long the note takes to fade to silence; absent = it holds its volume. */
  fadeMs?: number;
}

export interface JingleVoice {
  /** One cycle of a custom wave, or a plain square wave. */
  wave: 'square' | readonly number[];
  /** After `delayMs` the pitch steps `hz` above and below the note in turn. */
  vibrato?: { delayMs: number; everyMs: number; hz: number };
  notes: readonly JingleNote[];
}

/** Voices that start together (SPRITE_PRESENTATION.md §1.7). */
export type Jingle = readonly JingleVoice[];

export const jingleMs = (jingle: Jingle): number =>
  Math.max(0, ...jingle.map(voice => voice.notes.reduce((sum, note) => sum + note.ms, 0)));
