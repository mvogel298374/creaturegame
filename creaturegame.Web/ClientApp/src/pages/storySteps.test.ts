import { describe, it, expect } from 'vitest';
import { presentationFor, type ProfessorScript } from '../generations/presentation';
import { STORY_START, advance, answer, pressB, skipTalk, spoken, type StoryStep } from './storySteps';

const gen1 = presentationFor('One').professor;
const ALT: ProfessorScript = {
  name: 'ELM', playerName: 'GOLD', intro: ['Hi {PLAYER}'], lab: ['Look'], choose: 'Pick one',
  offers: { 152: 'The leaf one?' }, energetic: 'Lively', received: '{PLAYER} got {POKEMON}',
};

function talkThrough(script: ProfessorScript) {
  const heard: string[] = [];
  let step: StoryStep = STORY_START;
  while (step.at === 'talk') {
    heard.push(spoken(step, script, '').text);
    step = advance(step, script);
  }
  return { heard, step };
}

describe("the professor's talk", () => {
  it('runs the intro, then the lab, and stops at the balls', () => {
    const { heard, step } = talkThrough(gen1);
    expect(heard).toEqual([
      'Hello there! Welcome to the world of POKéMON!',
      'My name is OAK! People call me the POKéMON PROF!',
      'This world is inhabited by creatures called POKéMON!',
      'For some people, POKéMON are pets. Others use them for fights.',
      'Myself...',
      'I study POKéMON as a profession.',
      'RED!',
      'Your very own POKéMON legend is about to unfold!',
      "A world of dreams and adventures with POKéMON awaits! Let's go!",
      'Here, RED!',
      'There are 3 POKéMON here!',
      'Haha!',
      'They are inside the POKé BALLs.',
      'When I was young, I was a serious POKéMON trainer!',
    ]);
    expect(step).toEqual({ at: 'balls' });
    expect(spoken(step, gen1, '').text)
      .toBe('In my old age, I have only 3 left, but you can have one! Choose!');
  });

  it('can be skipped from any page, straight to the balls', () => {
    expect(skipTalk(STORY_START)).toEqual({ at: 'balls' });
    expect(skipTalk({ at: 'talk', page: 11 })).toEqual({ at: 'balls' });
  });

  it('reads its lines and names from the generation', () => {
    expect(talkThrough(ALT).heard).toEqual(['Hi GOLD', 'Look']);
    expect(spoken({ at: 'ask', speciesId: 152 }, ALT, 'CHIKORITA')).toEqual({ speaker: 'ELM', text: 'The leaf one?' });
  });
});

describe('picking a ball', () => {
  it.each([
    [4, 'CHARMANDER', 'fire'],
    [7, 'SQUIRTLE', 'water'],
    [1, 'BULBASAUR', 'plant'],
  ])('asks about species %i, %s, as the %s POKéMON', (speciesId, name, kind) => {
    expect(spoken({ at: 'ask', speciesId }, gen1, name)).toEqual({
      speaker: 'OAK', text: `So! You want the ${kind} POKéMON, ${name}?`,
    });
  });

  it('NO goes back to the balls', () => {
    expect(answer({ at: 'ask', speciesId: 1 }, false)).toEqual({ at: 'balls' });
  });

  it('YES gives the energetic line, the received line, then the nickname step', () => {
    let step = answer({ at: 'ask', speciesId: 1 }, true);
    expect(spoken(step, gen1, 'BULBASAUR')).toEqual({ speaker: 'OAK', text: 'This POKéMON is really energetic!' });
    step = advance(step, gen1);
    expect(spoken(step, gen1, 'BULBASAUR')).toEqual({ speaker: null, text: 'RED received a BULBASAUR!' });
    expect(advance(step, gen1)).toEqual({ at: 'name', speciesId: 1 });
  });

  it.each<StoryStep>([{ at: 'balls' }, { at: 'ask', speciesId: 1 }, { at: 'name', speciesId: 1 }])(
    'a stray click does not move past %j', step => {
      expect(advance(step, gen1)).toBe(step);
    });

  it('Escape answers NO, and moves the text on elsewhere', () => {
    expect(pressB({ at: 'ask', speciesId: 1 }, gen1)).toEqual({ at: 'balls' });
    expect(pressB(STORY_START, gen1)).toEqual({ at: 'talk', page: 1 });
    expect(pressB({ at: 'given', speciesId: 1, page: 1 }, gen1)).toEqual({ at: 'name', speciesId: 1 });
  });

  it.each<StoryStep>([{ at: 'balls' }, { at: 'name', speciesId: 1 }])('Escape does nothing at %j', step => {
    expect(pressB(step, gen1)).toBe(step);
  });
});
