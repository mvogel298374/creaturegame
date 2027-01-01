import type { TrainerCast, TrainerFigure, TrainerPicture } from './presentation';

const trainer = (name: string, file: string, gaps?: TrainerPicture['gaps']): TrainerFigure =>
  ({ name, picture: { src: `/sprites/story/trainers/${file}.png`, gaps } });

const YOUNGSTER = trainer('YOUNGSTER', 'youngster');
const LASS = trainer('LASS', 'lass');
const GENTLEMAN = trainer('GENTLEMAN', 'gentleman');
const BURGLAR = trainer('BURGLAR', 'burglar');
const SUPER_NERD = trainer('SUPER NERD', 'supernerd', [[28, 34], [34, 43]]);
const SWIMMER = trainer('SWIMMER', 'swimmer');
const FISHERMAN = trainer('FISHERMAN', 'fisher');
const SAILOR = trainer('SAILOR', 'sailor');
const JR_TRAINER_F = trainer('JR.TRAINER♀', 'jr.trainerf');
const ROCKER = trainer('ROCKER', 'rocker');
const ENGINEER = trainer('ENGINEER', 'engineer');
const BEAUTY = trainer('BEAUTY', 'beauty');
const COOLTRAINER_M = trainer('COOLTRAINER♂', 'cooltrainerm');
const COOLTRAINER_F = trainer('COOLTRAINER♀', 'cooltrainerf');
const BLACKBELT = trainer('BLACKBELT', 'blackbelt');
const CUE_BALL = trainer('CUE BALL', 'cueball');
const JUGGLER = trainer('JUGGLER', 'juggler');
const TAMER = trainer('TAMER', 'tamer');
const BIRD_KEEPER = trainer('BIRD KEEPER', 'birdkeeper');
const PSYCHIC = trainer('PSYCHIC', 'psychic');
const CHANNELER = trainer('CHANNELER', 'channeler');
const BUG_CATCHER = trainer('BUG CATCHER', 'bugcatcher');
const HIKER = trainer('HIKER', 'hiker');
const POKEMANIAC = trainer('POKéMANIAC', 'pokemaniac');
const GAMBLER = trainer('GAMBLER', 'gambler');

// pokered data/trainers/names.asm, data/text/text_2.asm and gfx/trainers.
export const GEN1_TRAINERS: TrainerCast = {
  classesByType: {
    Normal: [YOUNGSTER, LASS, GENTLEMAN],
    Fire: [BURGLAR, SUPER_NERD, COOLTRAINER_F],
    Water: [SWIMMER, FISHERMAN, SAILOR, JR_TRAINER_F],
    Electric: [ROCKER, ENGINEER, COOLTRAINER_F],
    Grass: [LASS, BEAUTY, COOLTRAINER_M],
    Ice: [COOLTRAINER_M, COOLTRAINER_F],
    Fighting: [BLACKBELT, CUE_BALL, COOLTRAINER_F],
    Poison: [JUGGLER, TAMER, BEAUTY],
    Ground: [HIKER, TAMER, COOLTRAINER_F],
    Flying: [BIRD_KEEPER, JR_TRAINER_F],
    Psychic: [PSYCHIC, CHANNELER],
    Bug: [BUG_CATCHER, LASS],
    Rock: [HIKER, POKEMANIAC, COOLTRAINER_F],
    Ghost: [CHANNELER, GENTLEMAN],
    Dragon: [TAMER, COOLTRAINER_M, COOLTRAINER_F],
  },
  otherClasses: [COOLTRAINER_M, COOLTRAINER_F, GAMBLER],
  bosses: {
    Tamsin: LASS, Barrett: GENTLEMAN, Dax: YOUNGSTER, Rhea: LASS, Cole: YOUNGSTER, Perrin: GENTLEMAN,
    Scorch: BURGLAR, Cinder: BURGLAR, Ember: COOLTRAINER_F, Ignatia: COOLTRAINER_F, Pyra: COOLTRAINER_F, Ashlin: SUPER_NERD,
    Brook: JR_TRAINER_F, Finn: SWIMMER, Wade: FISHERMAN, Nerissa: JR_TRAINER_F, Coral: JR_TRAINER_F, Tidus: SAILOR,
    Ampere: ENGINEER, Volt: ROCKER, Elektra: COOLTRAINER_F, Sparx: ROCKER, Dynamo: ENGINEER, Voltaire: ROCKER,
    Moss: COOLTRAINER_M, Fern: LASS, Bramble: COOLTRAINER_M, Thorn: COOLTRAINER_M, Willow: BEAUTY, Verdi: COOLTRAINER_M,
    Rime: COOLTRAINER_F, Frost: COOLTRAINER_M, Sleet: COOLTRAINER_M, Icarus: COOLTRAINER_M, Neve: COOLTRAINER_F, Boreal: COOLTRAINER_M,
    Bram: BLACKBELT, Knox: CUE_BALL, Tora: COOLTRAINER_F, Kaito: BLACKBELT, Brawn: CUE_BALL, Ryker: BLACKBELT,
    Nox: JUGGLER, Vesna: BEAUTY, Venn: JUGGLER, Toxa: BEAUTY, Morrow: TAMER, Bane: TAMER,
    Sandor: HIKER, Marl: HIKER, Dune: COOLTRAINER_F, Terra: COOLTRAINER_F, Loam: HIKER, Quarrick: TAMER,
    Swift: BIRD_KEEPER, Wren: JR_TRAINER_F, Gale: JR_TRAINER_F, Aero: BIRD_KEEPER, Zephyra: JR_TRAINER_F, Cirrus: BIRD_KEEPER,
    Mirren: CHANNELER, Enigma: PSYCHIC, Mesmer: PSYCHIC, Kismet: CHANNELER, Oracle: CHANNELER, Solace: PSYCHIC,
    Cricket: BUG_CATCHER, Aria: LASS, Weevil: BUG_CATCHER, Mantid: BUG_CATCHER, Chryssa: LASS, Hollis: BUG_CATCHER,
    Slate: POKEMANIAC, Garnet: COOLTRAINER_F, Cragg: HIKER, Boulder: HIKER, Sienna: COOLTRAINER_F, Basalt: POKEMANIAC,
    Grimm: GENTLEMAN, Hesper: CHANNELER, Fenwick: GENTLEMAN, Wraith: CHANNELER, Lumen: CHANNELER, Shade: GENTLEMAN,
    Drago: TAMER, Tiamat: COOLTRAINER_F, Draken: COOLTRAINER_M, Wyverna: COOLTRAINER_F, Ryu: COOLTRAINER_M, Vesper: COOLTRAINER_F,
    Marsh: GAMBLER, Quill: COOLTRAINER_M, Sable: COOLTRAINER_F, Vale: COOLTRAINER_F, Rex: GAMBLER, Nova: COOLTRAINER_F,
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
};
