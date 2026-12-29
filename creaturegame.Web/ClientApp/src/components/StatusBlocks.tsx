import type { ReactNode } from 'react';
import type { StatusBlockId, StatusPage, StatusScreen } from '../generations/presentation';
import type { DamageRange } from '../hooks/useDamageRanges';
import type { PlayerOverview } from '../types/PlayerOverview';
import { levelUpGoal, rankBar, type BarComparison } from '../battle/statusScreen';
import { formatDamageRange, formatMoveName, formatStage, formatStatus } from '../utils/format';
import { hpPercent, hpState } from '../utils/hp';
import { TypeBadge } from './TypeBadge';

interface BlockProps {
  d: PlayerOverview;
  screen: StatusScreen;
  ranges: DamageRange[] | null;
  enemy: boolean;
  versus: BarComparison;
  onVersus: (versus: BarComparison) => void;
}

function Field({ label, children }: { label: string; children: ReactNode }) {
  return <div className="ui-field"><span>{label}</span><span>{children}</span></div>;
}

function Sprite({ d }: { d: PlayerOverview }) {
  return <img className="overview-sprite" src={`/sprites/front/${d.speciesId}.png`} alt="" draggable={false} />;
}

function Picture({ d }: BlockProps) {
  return (
    <div className="overview-picture">
      <Sprite d={d} />
      <span>№.{String(d.speciesId).padStart(3, '0')}</span>
    </div>
  );
}

function Vitals({ d, enemy }: BlockProps) {
  const goal = levelUpGoal(d);
  return (
    <div className="ui-lined">
      <span className="ui-title">{d.name}</span>
      <Field label={`Lv${d.level}`}>{d.speciesName}</Field>
      <div className="overview-bar">
        <div className={`bar-fill bar-fill--${hpState(d.hp, d.maxHp)}`} style={{ width: `${hpPercent(d.hp, d.maxHp)}%` }} />
      </div>
      <Field label="HP">{d.hp}/{d.maxHp}</Field>
      {!enemy && (
        <>
          <div className="overview-bar">
            <div className="bar-fill bar-fill--xp" style={{ width: `${hpPercent(d.xpThisLevel, d.xpToNextLevel)}%` }} />
          </div>
          <Field label="EXP POINTS">{d.experience.toLocaleString('en-US')}</Field>
          <Field label="LEVEL UP">{goal.left.toLocaleString('en-US')} to Lv{goal.level}</Field>
        </>
      )}
      <Field label="STATUS/">{formatStatus(d.status, d.hp)}</Field>
    </div>
  );
}

const COMPARISONS: { id: BarComparison; label: string; median: string }[] = [
  { id: 'all', label: 'VS ALL', median: 'the median species' },
  { id: 'species', label: 'VS SAME SPECIES', median: 'the median of its own species' },
];

function RankBar({ rank, median }: { rank: number; median: string }) {
  const bar = rankBar(rank);
  const reading = rank === 50 ? 'at' : bar.below ? 'below' : 'above';
  return (
    <div className="overview-rank" role="img" aria-label={`${reading} ${median}`}>
      <div
        className={`overview-rank-fill ${bar.below ? 'overview-rank-fill--below' : ''}`}
        style={{ left: `${bar.left}%`, width: `${bar.width}%` }}
      />
    </div>
  );
}

function Stats({ d, screen, versus, onVersus }: BlockProps) {
  const { median } = COMPARISONS.find(c => c.id === versus)!;
  return (
    <div className="ui-boxed">
      <div className="overview-versus" role="group" aria-label="Compare the stat bars">
        {COMPARISONS.map(c => (
          <button key={c.id} className="ui-btn" aria-pressed={c.id === versus} onClick={() => onVersus(c.id)}>
            {c.label}
          </button>
        ))}
      </div>
      {screen.statRows.map(({ stat, label }) => {
        const s = d.stats.find(row => row.label === stat);
        return s && (
          <div className="overview-stat-row" key={stat}>
            <span>{label}</span>
            <span className="overview-stat-value">{s.value}</span>
            <RankBar rank={versus === 'species' ? s.speciesRank : s.rank} median={median} />
            <small>
              <span className="overview-chip--dv">DV {s.dv}</span> · <span className="overview-chip--ev">EV {s.statExp.toLocaleString('en-US')}</span>
            </small>
          </div>
        );
      })}
      <small className="ui-field"><span>BASE TOTAL</span><span>{d.baseStatTotal}</span></small>
      {d.stages && d.stages.length > 0 && (
        <small className="ui-field">
          <span>STAGES</span>
          <span>{d.stages.map(s => `${s.stat} ${formatStage(s.stage)}`).join(' · ')}</span>
        </small>
      )}
    </div>
  );
}

function Identity({ d }: BlockProps) {
  return (
    <div className="ui-lined">
      <Field label="TYPE1/"><TypeBadge type={d.type1} size="md" /></Field>
      {d.type2 && <Field label="TYPE2/"><TypeBadge type={d.type2} size="md" /></Field>}
      {d.trainer && (
        <>
          <Field label="ID№/">{String(d.trainer.id).padStart(5, '0')}</Field>
          <Field label="OT/">{d.trainer.name}</Field>
        </>
      )}
    </div>
  );
}

function Header({ d }: BlockProps) {
  return (
    <div className="overview-strip">
      <Sprite d={d} />
      <span className="ui-title">{d.name}</span>
      <span>Lv{d.level}</span>
      <span className="overview-strip-end">HP {d.hp}/{d.maxHp}</span>
    </div>
  );
}

const MOVE_SLOTS = 4;

function Moves({ d, ranges }: BlockProps) {
  const empty = Math.max(0, MOVE_SLOTS - d.moves.length);
  return (
    <div className="ui-boxed overview-moves">
      {d.moves.map((m, i) => {
        const dmg = formatDamageRange(ranges?.[i]?.min, ranges?.[i]?.max);
        return (
          <div className="overview-move" key={i}>
            <div className="ui-field">
              <span className="overview-move-name">{formatMoveName(m.name)}</span>
              <span>PP {m.ppCurrent}/{m.ppMax}</span>
            </div>
            <div className="overview-move-meta">
              <TypeBadge type={m.type} size="sm" />
              <span>{m.category.toUpperCase()}</span>
              <span>POW {m.power > 0 ? m.power : '—'}</span>
              <span>ACC {m.accuracy > 0 ? m.accuracy : '—'}</span>
              {dmg && <span>DMG {dmg}</span>}
            </div>
            {m.description && <small>{m.description}</small>}
          </div>
        );
      })}
      {Array.from({ length: empty }, (_, i) => (
        <div className="overview-move" key={`empty-${i}`}>
          <div className="ui-field"><span className="overview-move-name">-</span><span>PP --</span></div>
        </div>
      ))}
    </div>
  );
}

const BLOCKS: Record<StatusBlockId, (props: BlockProps) => ReactNode> = {
  picture: Picture,
  vitals: Vitals,
  stats: Stats,
  identity: Identity,
  header: Header,
  moves: Moves,
};

export function StatusPageView({ page, ...props }: BlockProps & { page: StatusPage }) {
  const draw = (ids: readonly StatusBlockId[]) =>
    ids.map(id => {
      const Block = BLOCKS[id];
      return <Block key={id} {...props} />;
    });
  return (
    <>
      <div className={`overview-top ${page.top.length > 1 ? 'overview-top--split' : ''}`}>{draw(page.top)}</div>
      <div className={`overview-main ${page.main.length > 1 ? 'overview-main--split' : ''}`}>{draw(page.main)}</div>
    </>
  );
}
