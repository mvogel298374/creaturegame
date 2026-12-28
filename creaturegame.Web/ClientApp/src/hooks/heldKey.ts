// A held key keeps pressing whichever button gets focus next, so its repeats are dropped.
export function dropHeldPress(e: Pick<KeyboardEvent, 'key' | 'repeat' | 'preventDefault'>): void {
  if (e.repeat && (e.key === 'Enter' || e.key === ' ')) e.preventDefault();
}
