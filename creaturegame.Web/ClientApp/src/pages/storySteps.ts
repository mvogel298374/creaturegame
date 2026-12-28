import type { ProfessorScript, StoryPicture } from '../generations/presentation';

export type StoryStep =
  | { at: 'talk'; page: number }
  | { at: 'askName'; skipped: boolean }
  | { at: 'balls' }
  | { at: 'ask'; speciesId: number }
  | { at: 'given'; speciesId: number; page: number }
  | { at: 'name'; speciesId: number };

export const STORY_START: StoryStep = { at: 'talk', page: 0 };

interface TalkPage {
  text: string;
  picture: StoryPicture;
}

const introPages = (script: ProfessorScript): TalkPage[] =>
  script.intro.flatMap(({ picture, lines }) => lines.map(text => ({ text, picture })));
const talkPages = (script: ProfessorScript): TalkPage[] => [
  ...introPages(script),
  ...script.legend.map(text => ({ text, picture: script.playerPortrait })),
  ...script.lab.map(text => ({ text, picture: script.portrait })),
];
const givenPages = (script: ProfessorScript) => [script.energetic, script.received];

export function advance(step: StoryStep, script: ProfessorScript): StoryStep {
  if (step.at === 'talk') {
    const page = step.page + 1;
    if (page === introPages(script).length) return { at: 'askName', skipped: false };
    return page < talkPages(script).length ? { ...step, page } : { at: 'balls' };
  }
  if (step.at === 'given')
    return step.page + 1 < givenPages(script).length
      ? { ...step, page: step.page + 1 }
      : { at: 'name', speciesId: step.speciesId };
  return step;
}

/** Stops at the name question unless it has been answered. */
export function skipTalk(step: StoryStep, script: ProfessorScript): StoryStep {
  if (step.at !== 'talk') return step;
  return step.page < introPages(script).length ? { at: 'askName', skipped: true } : { at: 'balls' };
}

export function giveName(step: StoryStep, script: ProfessorScript): StoryStep {
  if (step.at !== 'askName') return step;
  return step.skipped ? { at: 'balls' } : { at: 'talk', page: introPages(script).length };
}

export function answer(step: StoryStep, yes: boolean): StoryStep {
  if (step.at !== 'ask') return step;
  return yes ? { at: 'given', speciesId: step.speciesId, page: 0 } : { at: 'balls' };
}

/** B (Escape): NO at the question, otherwise the text moves on. */
export function pressB(step: StoryStep, script: ProfessorScript): StoryStep {
  return step.at === 'ask' ? answer(step, false) : advance(step, script);
}

/** The table with the balls: from the lab lines on. */
export function tableIsOut(step: StoryStep, script: ProfessorScript): boolean {
  if (step.at === 'talk') return step.page >= introPages(script).length + script.legend.length;
  return step.at !== 'askName';
}

/** `current` is -1 when no ball has the focus. */
export function nextBall(current: number, key: 'ArrowLeft' | 'ArrowRight', count: number): number {
  if (current < 0) return key === 'ArrowRight' ? 0 : count - 1;
  return Math.min(count - 1, Math.max(0, current + (key === 'ArrowRight' ? 1 : -1)));
}

/** Null from the balls on, where the table stands alone. */
export function pictureAt(step: StoryStep, script: ProfessorScript): StoryPicture | null {
  if (step.at === 'talk') return talkPages(script)[step.page].picture;
  return step.at === 'askName' ? script.playerPortrait : null;
}

export const storyPictures = (script: ProfessorScript): StoryPicture[] =>
  [...new Set(talkPages(script).map(page => page.picture))];

/** The text box's content; `speaker` is null for the narrator's "received" line. */
export function spoken(
  step: StoryStep,
  script: ProfessorScript,
  player: string,
  pokemon: string,
): { speaker: string | null; text: string } {
  const fill = (text: string) => text.replaceAll('{PLAYER}', () => player).replaceAll('{POKEMON}', () => pokemon);
  const says = (text: string) => ({ speaker: script.name, text: fill(text) });
  switch (step.at) {
    case 'talk': return says(talkPages(script)[step.page].text);
    case 'askName': return says(script.askName);
    case 'balls': return says(script.choose);
    case 'ask': return says(script.offers[step.speciesId]);
    case 'given':
      if (step.page === 0) return says(script.energetic);
      return { speaker: null, text: fill(script.received) };
    case 'name': return { speaker: null, text: fill(script.received) };
  }
}
