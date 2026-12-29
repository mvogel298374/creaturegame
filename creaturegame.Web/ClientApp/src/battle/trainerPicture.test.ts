import { describe, it, expect } from 'vitest';
import { clearSurround } from './trainerPicture';

const picture = (rows: string[]) =>
  new Uint8ClampedArray(rows.join('').split('').flatMap(c => { const v = c === '#' ? 0 : 255; return [v, v, v, 255]; }));
const alphas = (rgba: Uint8ClampedArray, width: number) =>
  Array.from({ length: rgba.length / 4 / width }, (_, y) =>
    Array.from({ length: width }, (_, x) => (rgba[(y * width + x) * 4 + 3] ? '#' : '.')).join(''));

describe('clearSurround', () => {
  it('clears the white that reaches an edge and keeps the white inside the figure', () => {
    const rgba = picture(['     ', ' ### ', ' # # ', ' ### ', ' # # ']);
    clearSurround(rgba, 5, 5);
    expect(alphas(rgba, 5)).toEqual(['.....', '.###.', '.###.', '.###.', '.#.#.']);
  });

  it('treats known gaps in the outline as closed', () => {
    const rows = ['     ', ' ### ', ' #   ', ' ### ', '     '];
    const leaky = picture(rows);
    clearSurround(leaky, 5, 5);
    expect(alphas(leaky, 5)[2]).toBe('.#...');
    const sealed = picture(rows);
    clearSurround(sealed, 5, 5, [[3, 2]]);
    expect(alphas(sealed, 5)[2]).toBe('.###.');
  });
});
