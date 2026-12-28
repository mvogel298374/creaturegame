import { useEffect, type KeyboardEvent } from 'react';
import { playBallOpen, playCryFile } from '../battle/AudioEngine';
import { TypeBadge } from '../components/TypeBadge';
import type { Species } from '../types/Species';
import { PokeBall } from './PokeBall';
import { nextBall } from './storySteps';

const RISE_MS = 300; // matches story-rise in NewGame.css

interface Props {
  species: readonly Species[];
  pickedId: number | null;
  canPick: boolean;
  onPick: (species: Species) => void;
}

export function StoryTable({ species, pickedId, canPick, onPick }: Props) {
  return (
    <div className="story-table">
      {species.map((s, i) => {
        const open = s.id === pickedId;
        return (
          <div key={s.id} className="story-slot">
            <button
              className="story-ball"
              aria-label={`Poké Ball ${i + 1}`}
              aria-pressed={open}
              disabled={!canPick}
              onClick={e => { e.stopPropagation(); if (!open) onPick(s); }}
            >
              <PokeBall part={open ? 'lid' : 'closed'} />
            </button>
            {open && <PoppedOut species={s} />}
          </div>
        );
      })}
    </div>
  );
}

function PoppedOut({ species }: { species: Species }) {
  const { id, type1, type2 } = species;
  const name = species.name.toUpperCase();

  useEffect(() => {
    playBallOpen();
    const timer = setTimeout(() => playCryFile(id), RISE_MS);
    return () => clearTimeout(timer);
  }, [id]);

  return (
    <>
      <img
        className="story-popped"
        src={`/sprites/front/${id}.png`}
        alt={name}
        draggable={false}
        onError={e => { e.currentTarget.style.visibility = 'hidden'; }}
      />
      <div className="story-bowl"><PokeBall part="bowl" /></div>
      <div className="story-card">
        <span>№.{String(id).padStart(3, '0')}</span>
        <strong>{name}</strong>
        <span className="story-card-types">
          <TypeBadge type={type1} />
          {type2 && <TypeBadge type={type2} />}
        </span>
      </div>
    </>
  );
}

/** Left and right move the focus along the balls. */
export function moveAlongBalls(e: KeyboardEvent<HTMLElement>) {
  if (e.key !== 'ArrowLeft' && e.key !== 'ArrowRight') return;
  const balls = [...e.currentTarget.querySelectorAll<HTMLButtonElement>('.story-ball:enabled')];
  if (balls.length === 0) return;
  e.preventDefault();
  balls[nextBall(balls.findIndex(ball => ball === document.activeElement), e.key, balls.length)].focus();
}
