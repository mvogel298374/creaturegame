const COLORS: Record<string, string> = {
  K: 'currentColor', R: '#d6362b', H: '#f9b8ac', D: '#9c2019', W: '#fbfaf3', S: '#b4b8ad',
};

const LOWER_HALF = [
  'KWWWWWWWWWWWWSSK',
  '.KWWWWWWWWWWSSK.',
  '.KWWWWWWWWWSSSK.',
  '..KWWWWWWWSSSK..',
  '...KKSSSSSSKK...',
  '.....KKKKKK.....',
];

const CLOSED = [
  '.....KKKKKK.....',
  '...KKRRRRRRKK...',
  '..KRRHHRRRRRRK..',
  '.KRRHHRRRRRRRDK.',
  '.KRHHRRRRRRRRDK.',
  'KRRHRRRRRRRRRDDK',
  'KRRRRRRKKRRRRDDK',
  'KRRRRRKWWKRRDDDK',
  'KKKKKKKWWKKKKKKK',
  'KWWWWWWKKWWWWSSK',
  ...LOWER_HALF,
];

const LID = [
  '....KKKKKKKK....',
  '..KKRHHRRRRDKK..',
  '.KRRHRRRRRRRDDK.',
  '.KRKKKKKKKKKKDK.',
  '.KKSSSSSSSSSSKK.',
  '..KKSSSSSSSSKK..',
  '...KKKKKKKKKK...',
];

const BOWL = [
  '.KKDDDDDDDDDDKK.',
  'KKKKKKKKKKKKKKKK',
  'KWWWWWWKKWWWWSSK',
  ...LOWER_HALF,
];

const PARTS = { closed: CLOSED, lid: LID, bowl: BOWL };

export function PokeBall({ part }: { part: keyof typeof PARTS }) {
  const rows = PARTS[part];
  const top = part === 'bowl' ? 16 - rows.length : 0;
  return (
    <svg viewBox="0 0 16 16" aria-hidden="true" shapeRendering="crispEdges">
      {rows.flatMap((row, y) =>
        [...row.matchAll(/([A-Z])\1*/g)].map(run => (
          <rect key={`${run.index}-${y}`} x={run.index} y={top + y} width={run[0].length} height={1} fill={COLORS[run[1]]} />
        )))}
    </svg>
  );
}
