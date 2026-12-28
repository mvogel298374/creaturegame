import type { ProfessorScript } from '../generations/presentation';

export type StoryStep =
  | { at: 'talk'; page: number }
  | { at: 'balls' }
  | { at: 'ask'; speciesId: number }
  | { at: 'given'; speciesId: number; page: number }
  | { at: 'name'; speciesId: number };

export const STORY_START: StoryStep = { at: 'talk', page: 0 };

const talkPages = (script: ProfessorScript) => [...script.intro, ...script.lab];
const givenPages = (script: ProfessorScript) => [script.energetic, script.received];

export function advance(step: StoryStep, script: ProfessorScript): StoryStep {
  if (step.at === 'talk')
    return step.page + 1 < talkPages(script).length ? { ...step, page: step.page + 1 } : { at: 'balls' };
  if (step.at === 'given')
    return step.page + 1 < givenPages(script).length
      ? { ...step, page: step.page + 1 }
      : { at: 'name', speciesId: step.speciesId };
  return step;
}

export function skipTalk(step: StoryStep): StoryStep {
  return step.at === 'talk' ? { at: 'balls' } : step;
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
  pokemon: string,
): { speaker: string | null; text: string } {
  const fill = (text: string) => text.replaceAll('{PLAYER}', script.playerName).replaceAll('{POKEMON}', pokemon);
  const says = (text: string) => ({ speaker: script.name, text: fill(text) });
  switch (step.at) {
    case 'talk': return says(talkPages(script)[step.page]);
    case 'balls': return says(script.choose);
    case 'ask': return says(script.offers[step.speciesId]);
    case 'given':
      if (step.page === 0) return says(script.energetic);
      return { speaker: null, text: fill(script.received) };
    case 'name': return { speaker: null, text: fill(script.received) };
  }
}
