import type { Jingle, JingleNote } from '../battle/jingle';

// pokered audio/sfx/level_up.asm; the conversion is in SPRITE_PRESENTATION.md §1.7.
const FRAME_MS = 70224 / 4194.304;
const FADE_STEP_MS = 1000 / 64;
const PITCHES = { C: 0xf82c, 'D#': 0xf96b, E: 0xf9ca, F: 0xfa23, G: 0xfac7, A: 0xfb58, 'A#': 0xfb9b };

type Pitch = keyof typeof PITCHES;
type Length = readonly [pitch: Pitch | null, length: number];

interface Channel {
  clock: 131072 | 65536;
  octave: number;
  /** pokered's toggle_perfect_pitch. */
  perfectPitch?: boolean;
}

const hertz = ({ clock, octave, perfectPitch }: Channel, pitch: Pitch): number =>
  clock / (-((PITCHES[pitch] - 0x10000) >> (octave - 1)) - (perfectPitch ? 1 : 0));

const notes = (channel: Channel, speed: number, volume: number, fade: number, lengths: readonly Length[]): JingleNote[] =>
  lengths.map(([pitch, length]) => ({
    ms: length * speed * FRAME_MS,
    ...(pitch && {
      hz: hertz(channel, pitch),
      volume: volume / 15,
      ...(fade > 0 && { fadeMs: volume * fade * FADE_STEP_MS }),
    }),
  }));

const LOW: Channel = { clock: 131072, octave: 4, perfectPitch: true };
const MIDDLE: Channel = { clock: 131072, octave: 4 };
const HIGH: Channel = { clock: 65536, octave: 5 };

export const GEN1_LEVEL_UP_JINGLE: Jingle = [
  {
    wave: 'square',
    notes: [
      ...notes(LOW, 6, 11, 4, [['F', 4]]),
      ...notes(LOW, 4, 11, 2, [['C', 2], ['F', 2], ['C', 2]]),
      ...notes(LOW, 6, 11, 3, [['D#', 2], ['D#', 2], ['E', 2]]),
      ...notes(LOW, 6, 11, 4, [['F', 8]]),
    ],
  },
  {
    wave: 'square',
    vibrato: { delayMs: 4 * FRAME_MS, everyMs: 3 * FRAME_MS, hz: 6 },
    notes: [
      ...notes(MIDDLE, 6, 12, 4, [['A', 4]]),
      ...notes(MIDDLE, 4, 12, 2, [['A', 2], ['A', 2], ['A', 2]]),
      ...notes(MIDDLE, 6, 12, 4, [['A#', 2], ['A#', 2], ['A#', 2], ['A', 8]]),
    ],
  },
  {
    // pokered audio/wave_samples.asm, .wave0
    wave: [0, 2, 4, 6, 8, 10, 12, 14, 15, 15, 15, 14, 14, 13, 13, 12, 12, 11, 10, 9, 8, 7, 6, 5, 4, 4, 3, 3, 2, 2, 1, 1],
    notes: [
      ...notes(HIGH, 6, 15, 0, [['A', 4]]),
      ...notes(HIGH, 4, 15, 0, [['F', 1], [null, 1], ['F', 1], [null, 1], ['F', 1], [null, 1]]),
      ...notes(HIGH, 6, 15, 0, [['G', 1], [null, 1], ['D#', 1], [null, 1], ['G', 1], [null, 1], ['A', 8]]),
    ],
  },
];
