import { hpPercent, hpState } from '../utils/hp';

export function HpBar({ id, hp, maxHp, showNumbers = false }: {
  id: number; hp: number; maxHp: number; showNumbers?: boolean;
}) {
  const known = maxHp > 1; // the reducer holds 1 until the real HP is known
  return (
    <div className="hp-row">
      <span className="bar-label">HP</span>
      <div className="bar-track">
        <div
          key={`${id}-${known}`} // a new element has no old width to slide from
          className={`bar-fill bar-fill--${hpState(known ? hp : 1, maxHp)}`}
          style={{ width: `${known ? hpPercent(hp, maxHp) : 100}%` }}
        />
      </div>
      {showNumbers && known && (
        <span className="hp-numbers">{hp}<span className="hp-sep">/</span>{maxHp}</span>
      )}
    </div>
  );
}
