import type { ProfessorScript } from '../generations/presentation';

export type StoryStep =
  | { at: 'talk'; page: number }
  | { at: 'askName'; skipped: boolean }
  | { at: 'balls' }
  | { at: 'ask'; speciesId: number }
  | { at: 'given'; speciesId: number; page: number }
  | { at: 'name'; speciesId: number };

export const STORY_START: StoryStep = { at: 'talk', page: 0 };

const talkPages = (script: ProfessorScript) => [...script.intro, ...script.legend, ...script.lab];
const givenPages = (script: ProfessorScript) => [script.energetic, script.received];

export function advance(step: StoryStep, script: ProfessorScript): StoryStep {
  if (step.at === 'talk') {
    const page = step.page + 1;
    if (page === script.intro.length) return { at: 'askName', skipped: false };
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
  return step.page < script.intro.length ? { at: 'askName', skipped: true } : { at: 'balls' };
}

export function giveName(step: StoryStep, script: ProfessorScript): StoryStep {
  if (step.at !== 'askName') return step;
  return step.skipped ? { at: 'balls' } : { at: 'talk', page: script.intro.length };
}

export function answer(step: StoryStep, yes: boolean): StoryStep {
  if (step.at !== 'ask') return step;
  return yes ? { at: 'given', speciesId: step.speciesId, page: 0 } : { at: 'balls' };
}

/** B (Escape): NO at the question, otherwise the text moves on. */
export function pressB(step: StoryStep, script: ProfessorScript): StoryStep {
  return step.at === 'ask' ? answer(step, false) : advance(step, script);
}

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
    case 'talk': return says(talkPages(script)[step.page]);
    case 'askName': return says(script.askName);
    case 'balls': return says(script.choose);
    case 'ask': return says(script.offers[step.speciesId]);
    case 'given':
      if (step.page === 0) return says(script.energetic);
      return { speaker: null, text: fill(script.received) };
    case 'name': return { speaker: null, text: fill(script.received) };
  }
}
