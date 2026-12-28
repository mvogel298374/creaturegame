import { describe, it, expect } from 'vitest';
import { presentationFor, type ProfessorScript } from '../generations/presentation';
import {
  STORY_START, advance, answer, giveName, nextBall, pictureAt, pressB, skipTalk, spoken, storyPictures, tableIsOut, type StoryStep,
} from './storySteps';

const gen1 = presentationFor('One').professor;
const introLength = gen1.intro.flatMap(scene => scene.lines).length;
const picture = (alt: string) => ({ src: `/${alt}.png`, alt, enter: 'fade' as const });
const ALT: ProfessorScript = {
  name: 'ELM', portrait: picture('ELM'), playerPortrait: picture('GOLD'),
  intro: [{ picture: picture('MARILL'), lines: ['Hi'] }], askName: 'You are?', legend: ['Hi {PLAYER}'], lab: ['Look'], choose: 'Pick one',
  offers: { 152: 'The leaf one?' }, energetic: 'Lively', received: '{PLAYER} got {POKEMON}',
};

function talkThrough(script: ProfessorScript) {
  const heard: string[] = [];
  const seen: (string | undefined)[] = [];
  let step: StoryStep = STORY_START;
  while (step.at === 'talk' || step.at === 'askName') {
    heard.push(spoken(step, script, 'ASH', '').text);
    seen.push(pictureAt(step, script)?.alt);
    step = step.at === 'askName' ? giveName(step, script) : advance(step, script);
  }
  return { heard, seen, step };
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
    expect(skipTalk({ at: 'talk', page: introLength - 1 }, gen1)).toEqual(question);
    expect(giveName(question, gen1)).toEqual({ at: 'balls' });
  });

  it('SKIP after the name question goes straight to the balls', () => {
    expect(skipTalk({ at: 'talk', page: introLength }, gen1)).toEqual({ at: 'balls' });
  });

  it.each(['A$$', '$&', "$'"])('says a name with a dollar sign as typed: %s', name => {
    expect(spoken({ at: 'talk', page: introLength }, gen1, name, '').text).toBe(`Right! So your name is ${name}!`);
  });

  it('reads its lines and names from the generation', () => {
    expect(talkThrough(ALT).heard).toEqual(['Hi', 'You are?', 'Hi ASH', 'Look']);
    expect(spoken({ at: 'ask', speciesId: 152 }, ALT, 'ASH', 'CHIKORITA')).toEqual({ speaker: 'ELM', text: 'The leaf one?' });
  });
});

describe('the pictures', () => {
  it('go Oak, Nidorino, the player from the name question on, then Oak again', () => {
    expect(talkThrough(gen1).seen).toEqual([
      'OAK', 'OAK',
      'NIDORINO', 'NIDORINO', 'NIDORINO', 'NIDORINO',
      'You', 'You', 'You', 'You', 'You',
      'OAK', 'OAK', 'OAK', 'OAK', 'OAK',
    ]);
  });

  it("Nidorino arrives with Nidorina's cry, as in Gen 1, and nobody else cries", () => {
    const cries = storyPictures(gen1).filter(p => p.cry !== undefined);
    expect(cries).toMatchObject([{ src: '/sprites/front/33.png', cry: 30 }]);
  });

  it('come from the generation', () => {
    expect(talkThrough(ALT).seen).toEqual(['MARILL', 'GOLD', 'GOLD', 'ELM']);
  });

  it.each<StoryStep>([{ at: 'balls' }, { at: 'ask', speciesId: 1 }, { at: 'name', speciesId: 1 }])(
    'give way to the choice at %j', step => {
      expect(pictureAt(step, gen1)).toBeNull();
    });
});

describe('the table with the balls', () => {
  it('comes out with the lab lines', () => {
    const firstLab = introLength + gen1.legend.length;
    expect(tableIsOut({ at: 'askName', skipped: false }, gen1)).toBe(false);
    expect(tableIsOut({ at: 'talk', page: firstLab - 1 }, gen1)).toBe(false);
    expect(tableIsOut({ at: 'talk', page: firstLab }, gen1)).toBe(true);
  });

  it.each<StoryStep>([
    { at: 'balls' }, { at: 'ask', speciesId: 1 }, { at: 'given', speciesId: 1, page: 0 }, { at: 'name', speciesId: 1 },
  ])('stays out at %j', step => {
    expect(tableIsOut(step, gen1)).toBe(true);
  });

  it.each([
    [-1, 'ArrowRight', 0], [-1, 'ArrowLeft', 2],
    [0, 'ArrowRight', 1], [2, 'ArrowLeft', 1],
    [2, 'ArrowRight', 2], [0, 'ArrowLeft', 0],
  ] as const)('the arrows go from ball %i with %s to ball %i', (from, key, to) => {
    expect(nextBall(from, key, 3)).toBe(to);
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
