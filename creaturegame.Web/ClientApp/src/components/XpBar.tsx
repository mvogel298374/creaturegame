export function XpBar({ owner, resets, xp, xpToNext }: {
  owner: number; resets: number; xp: number; xpToNext: number;
}) {
  const pct = xpToNext > 0 ? Math.max(0, Math.min(100, (xp / xpToNext) * 100)) : 0;
  return (
    <div className="xp-row">
      <span className="bar-label">XP</span>
      <div className="bar-track">
        <div
          key={`${owner}-${resets}`} // a new element has no old width to slide from
          className="bar-fill bar-fill--xp"
          style={{ width: `${pct}%` }}
        />
      </div>
    </div>
  );
}
