import type { TrainerPicture } from '../generations/presentation';

// Clears the white around the figure, not the white inside it (SPRITE_PRESENTATION.md → "The trainer intro").
export function clearSurround(
  rgba: Uint8ClampedArray, width: number, height: number, gaps: TrainerPicture['gaps'] = [],
): void {
  const open: number[] = [];
  const visit = (x: number, y: number) => {
    if (x < 0 || y < 0 || x >= width || y >= height) return;
    if (gaps.some(([gx, gy]) => gx === x && gy === y)) return;
    const i = (y * width + x) * 4;
    if (rgba[i + 3] === 0 || rgba[i] < 255 || rgba[i + 1] < 255 || rgba[i + 2] < 255) return;
    rgba[i + 3] = 0;
    open.push(x, y);
  };
  for (let x = 0; x < width; x++) { visit(x, 0); visit(x, height - 1); }
  for (let y = 0; y < height; y++) { visit(0, y); visit(width - 1, y); }
  while (open.length > 0) {
    const y = open.pop()!;
    const x = open.pop()!;
    visit(x - 1, y); visit(x + 1, y); visit(x, y - 1); visit(x, y + 1);
  }
}

/** Null when the picture can't be loaded. */
export async function loadTrainerPicture({ src, gaps }: TrainerPicture): Promise<HTMLCanvasElement | null> {
  const img = new Image();
  img.src = src;
  try {
    await img.decode();
  } catch {
    return null;
  }
  const canvas = document.createElement('canvas');
  canvas.width = img.naturalWidth;
  canvas.height = img.naturalHeight;
  const ctx = canvas.getContext('2d');
  if (!ctx) return null;
  ctx.drawImage(img, 0, 0);
  const pixels = ctx.getImageData(0, 0, canvas.width, canvas.height);
  clearSurround(pixels.data, canvas.width, canvas.height, gaps);
  ctx.putImageData(pixels, 0, 0);
  return canvas;
}
