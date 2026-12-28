import { describe, it, expect } from 'vitest';
import { presentationFor, type ProfessorScript } from '../generations/presentation';
import { STORY_START, advance, answer, giveName, pressB, skipTalk, spoken, type StoryStep } from './storySteps';

const gen1 = presentationFor('One').professor;
const ALT: ProfessorScript = {
  name: 'ELM', intro: ['Hi'], askName: 'You are?', legend: ['Hi {PLAYER}'], lab: ['Look'], choose: 'Pick one',
  offers: { 152: 'The leaf one?' }, energetic: 'Lively', received: '{PLAYER} got {POKEMON}',
};

function talkThrough(script: ProfessorScript) {
  const heard: string[] = [];
  let step: StoryStep = STORY_START;
  while (step.at === 'talk' || step.at === 'askName') {
    heard.push(spoken(step, script, 'ASH', '').text);
    step = step.at === 'askName' ? giveName(step, script) : advance(step, script);
  }
  return { heard, step };
}

describe("the professor's talk", () => {
  it('runs the intro, asks the name, uses it, and stops at the balls', () => {
    const { heard, step } = talkThrough(gen1);
    expect(heard).toEqual([
      'Hello there! Welcome to the world of POKéMON!',
      'My name is OAK! People call me the POKéMON PROF!',
      'This world is inhabited by creatures called POKéMON!',
      'For some people, POKéMON are pets. Others use them for fights.',
      'Myself...',
      'I study POKéMON as a profession.',
      'First, what is your name?',
      'Right! So your name is ASH!',
      'ASH!',
      'Your very own POKéMON legend is about to unfold!',
      "A world of dreams and adventures with POKéMON awaits! Let's go!",
      'Here, ASH!',
      'There are 3 POKéMON here!',
      'Haha!',
      'They are inside the POKé BALLs.',
      'When I was young, I was a serious POKéMON trainer!',
    ]);
    expect(step).toEqual({ at: 'balls' });
    expect(spoken(step, gen1, 'ASH', '').text)
      .toBe('In my old age, I have only 3 left, but you can have one! Choose!');
  });

  it('SKIP before the name question stops there, then goes on to the balls', () => {
    const question = skipTalk(STORY_START, gen1);
    expect(spoken(question, gen1, 'RED', '').text).toBe('First, what is your name?');
    expect(skipTalk({ at: 'talk', page: gen1.intro.length - 1 }, gen1)).toEqual(question);
    expect(giveName(question, gen1)).toEqual({ at: 'balls' });
  });

  it('SKIP after the name question goes straight to the balls', () => {
    expect(skipTalk({ at: 'talk', page: gen1.intro.length }, gen1)).toEqual({ at: 'balls' });
  });

  it.each(['A$$', '$&', "$'"])('says a name with a dollar sign as typed: %s', name => {
    expect(spoken({ at: 'talk', page: gen1.intro.length }, gen1, name, '').text).toBe(`Right! So your name is ${name}!`);
  });

  it('reads its lines and names from the generation', () => {
    expect(talkThrough(ALT).heard).toEqual(['Hi', 'You are?', 'Hi ASH', 'Look']);
    expect(spoken({ at: 'ask', speciesId: 152 }, ALT, 'ASH', 'CHIKORITA')).toEqual({ speaker: 'ELM', text: 'The leaf one?' });
  });
});

describe('picking a ball', () => {
  it.each([
    [4, 'CHARMANDER', 'fire'],
    [7, 'SQUIRTLE', 'water'],
    [1, 'BULBASAUR', 'plant'],
  ])('asks about species %i, %s, as the %s POKéMON', (speciesId, name, kind) => {
    expect(spoken({ at: 'ask', speciesId }, gen1, 'ASH', name)).toEqual({
      speaker: 'OAK', text: `So! You want the ${kind} POKéMON, ${name}?`,
    });
  });

  it('NO goes back to the balls', () => {
    expect(answer({ at: 'ask', speciesId: 1 }, false)).toEqual({ at: 'balls' });
  });

  it('YES gives the energetic line, the received line, then the nickname step', () => {
    let step = answer({ at: 'ask', speciesId: 1 }, true);
    expect(spoken(step, gen1, 'ASH', 'BULBASAUR')).toEqual({ speaker: 'OAK', text: 'This POKéMON is really energetic!' });
    step = advance(step, gen1);
    expect(spoken(step, gen1, 'ASH', 'BULBASAUR')).toEqual({ speaker: null, text: 'ASH received a BULBASAUR!' });
    expect(advance(step, gen1)).toEqual({ at: 'name', speciesId: 1 });
  });

  it.each<StoryStep>([
    { at: 'askName', skipped: false }, { at: 'balls' }, { at: 'ask', speciesId: 1 }, { at: 'name', speciesId: 1 },
  ])(
    'a stray click does not move past %j', step => {
      expect(advance(step, gen1)).toBe(step);
    });

  it('Escape answers NO, and moves the text on elsewhere', () => {
    expect(pressB({ at: 'ask', speciesId: 1 }, gen1)).toEqual({ at: 'balls' });
    expect(pressB(STORY_START, gen1)).toEqual({ at: 'talk', page: 1 });
    expect(pressB({ at: 'given', speciesId: 1, page: 1 }, gen1)).toEqual({ at: 'name', speciesId: 1 });
  });

  it.each<StoryStep>([
    { at: 'askName', skipped: true }, { at: 'balls' }, { at: 'name', speciesId: 1 },
  ])('Escape does nothing at %j', step => {
    expect(pressB(step, gen1)).toBe(step);
  });
});
