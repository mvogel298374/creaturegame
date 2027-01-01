import type { TrainerCast, TrainerFigure, TrainerPicture } from './presentation';

const trainer = (name: string, file: string, gaps?: TrainerPicture['gaps']): TrainerFigure =>
  ({ name, picture: { src: `/sprites/story/trainers/${file}.png`, gaps } });

// pokered data/trainers/names.asm, data/text/text_2.asm and gfx/trainers.
export const GEN1_TRAINERS: TrainerCast = {
  classes: {
    youngster: trainer('YOUNGSTER', 'youngster'),
    lass: trainer('LASS', 'lass'),
    gentleman: trainer('GENTLEMAN', 'gentleman'),
    burglar: trainer('BURGLAR', 'burglar'),
    'super-nerd': trainer('SUPER NERD', 'supernerd', [[28, 34], [34, 43]]),
    swimmer: trainer('SWIMMER', 'swimmer'),
    fisherman: trainer('FISHERMAN', 'fisher'),
    sailor: trainer('SAILOR', 'sailor'),
    'jr-trainer-f': trainer('JR.TRAINER♀', 'jr.trainerf'),
    rocker: trainer('ROCKER', 'rocker'),
    engineer: trainer('ENGINEER', 'engineer'),
    beauty: trainer('BEAUTY', 'beauty'),
    'cooltrainer-m': trainer('COOLTRAINER♂', 'cooltrainerm'),
    'cooltrainer-f': trainer('COOLTRAINER♀', 'cooltrainerf'),
    blackbelt: trainer('BLACKBELT', 'blackbelt'),
    'cue-ball': trainer('CUE BALL', 'cueball'),
    juggler: trainer('JUGGLER', 'juggler'),
    tamer: trainer('TAMER', 'tamer'),
    'bird-keeper': trainer('BIRD KEEPER', 'birdkeeper'),
    psychic: trainer('PSYCHIC', 'psychic'),
    channeler: trainer('CHANNELER', 'channeler'),
    'bug-catcher': trainer('BUG CATCHER', 'bugcatcher'),
    hiker: trainer('HIKER', 'hiker'),
    pokemaniac: trainer('POKéMANIAC', 'pokemaniac'),
    gambler: trainer('GAMBLER', 'gambler'),
  },
  leaders: {
    Brock: trainer('Brock', 'brock'),
    Misty: trainer('Misty', 'misty'),
    'Lt. Surge': trainer('Lt. Surge', 'lt.surge'),
    Erika: trainer('Erika', 'erika'),
    Koga: trainer('Koga', 'koga'),
    Sabrina: trainer('Sabrina', 'sabrina'),
    Blaine: trainer('Blaine', 'blaine'),
    Giovanni: trainer('Giovanni', 'giovanni'),
  },
  wantsToFight: '{TRAINER} wants to fight!',
  sentOut: '{TRAINER} sent out {POKEMON}!',
  usedItem: '{TRAINER} used {ITEM} on {POKEMON}!',
  defeated: '{PLAYER} defeated {TRAINER}!',
  prizeMoney: '{PLAYER} got {MONEY}₽ for winning!',
};
