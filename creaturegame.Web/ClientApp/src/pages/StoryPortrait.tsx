import { useEffect } from 'react';
import { playCryFile } from '../battle/AudioEngine';
import type { StoryPicture } from '../generations/presentation';

const SLIDE_MS = 250; // matches story-slide in NewGame.css

export function StoryPortrait({ picture }: { picture: StoryPicture }) {
  const { src, alt, enter, ink, flipped, cry } = picture;

  useEffect(() => {
    if (cry === undefined) return;
    const timer = setTimeout(() => playCryFile(cry), SLIDE_MS);
    return () => clearTimeout(timer);
  }, [cry]);

  const look = `${ink ? ' story-portrait--ink' : ''}${flipped ? ' story-portrait--flipped' : ''}`;
  return (
    <img
      className={`story-portrait story-portrait--${enter}${look}`}
      src={src}
      alt={alt}
      draggable={false}
      onError={e => { e.currentTarget.style.visibility = 'hidden'; }}
    />
  );
}
