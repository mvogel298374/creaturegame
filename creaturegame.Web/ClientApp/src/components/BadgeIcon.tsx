import { useState, type ReactNode } from 'react';
import type { BadgeView } from '../battle/badges';
import './Badges.css';

export function BadgeIcon({ badge, className = '', fallback = null }: {
  badge: BadgeView;
  className?: string;
  /** Shown when the picture doesn't load. */
  fallback?: ReactNode;
}) {
  const { src, width, height, x, y, size } = badge.picture;
  const [failedSrc, setFailedSrc] = useState<string | null>(null);
  if (failedSrc === src) return <>{fallback}</>;
  return (
    <span className={`badge-icon ${className}`.trim()} aria-hidden="true">
      <img
        src={src}
        alt=""
        draggable={false}
        style={{ width: `${(100 * width) / size}%`, transform: `translate(${(-100 * x) / width}%, ${(-100 * y) / height}%)` }}
        onError={() => setFailedSrc(src)}
      />
    </span>
  );
}
