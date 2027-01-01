using creaturegame.Attacks;

namespace creaturegame.Generations;

/// <summary>Gen 1's trainer classes with their base money, and our own boss names.</summary>
public static class Gen1Trainers
{
    // pokered data/trainers/pic_pointers_money.asm.
    private static readonly TrainerClass Youngster = new("youngster", 15);
    private static readonly TrainerClass Lass = new("lass", 15);
    private static readonly TrainerClass Gentleman = new("gentleman", 70);
    private static readonly TrainerClass Burglar = new("burglar", 90);
    private static readonly TrainerClass SuperNerd = new("super-nerd", 25);
    private static readonly TrainerClass Swimmer = new("swimmer", 5);
    private static readonly TrainerClass Fisherman = new("fisherman", 35);
    private static readonly TrainerClass Sailor = new("sailor", 30);
    private static readonly TrainerClass JrTrainerF = new("jr-trainer-f", 20);
    private static readonly TrainerClass Rocker = new("rocker", 25);
    private static readonly TrainerClass Engineer = new("engineer", 50);
    private static readonly TrainerClass Beauty = new("beauty", 70);
    private static readonly TrainerClass CooltrainerM = new("cooltrainer-m", 35);
    private static readonly TrainerClass CooltrainerF = new("cooltrainer-f", 35);
    private static readonly TrainerClass Blackbelt = new("blackbelt", 25);
    private static readonly TrainerClass CueBall = new("cue-ball", 25);
    private static readonly TrainerClass Juggler = new("juggler", 35);
    private static readonly TrainerClass Tamer = new("tamer", 40);
    private static readonly TrainerClass BirdKeeper = new("bird-keeper", 25);
    private static readonly TrainerClass Psychic = new("psychic", 10);
    private static readonly TrainerClass Channeler = new("channeler", 30);
    private static readonly TrainerClass BugCatcher = new("bug-catcher", 10);
    private static readonly TrainerClass Hiker = new("hiker", 35);
    private static readonly TrainerClass Pokemaniac = new("pokemaniac", 50);
    private static readonly TrainerClass Gambler = new("gambler", 70);

    public static readonly TrainerRoster Roster = new(
        new Dictionary<DamageType, TypeTrainers>
        {
            [DamageType.Normal] = new(
                [Youngster, Lass, Gentleman],
                [
                    ("Tamsin", Lass),
                    ("Barrett", Gentleman),
                    ("Dax", Youngster),
                    ("Rhea", Lass),
                    ("Cole", Youngster),
                    ("Perrin", Gentleman),
                ]
            ),
            [DamageType.Fire] = new(
                [Burglar, SuperNerd, CooltrainerF],
                [
                    ("Scorch", Burglar),
                    ("Cinder", Burglar),
                    ("Ember", CooltrainerF),
                    ("Ignatia", CooltrainerF),
                    ("Pyra", CooltrainerF),
                    ("Ashlin", SuperNerd),
                ]
            ),
            [DamageType.Water] = new(
                [Swimmer, Fisherman, Sailor, JrTrainerF],
                [
                    ("Brook", JrTrainerF),
                    ("Finn", Swimmer),
                    ("Wade", Fisherman),
                    ("Nerissa", JrTrainerF),
                    ("Coral", JrTrainerF),
                    ("Tidus", Sailor),
                ]
            ),
            [DamageType.Electric] = new(
                [Rocker, Engineer, CooltrainerF],
                [
                    ("Ampere", Engineer),
                    ("Volt", Rocker),
                    ("Elektra", CooltrainerF),
                    ("Sparx", Rocker),
                    ("Dynamo", Engineer),
                    ("Voltaire", Rocker),
                ]
            ),
            [DamageType.Grass] = new(
                [Lass, Beauty, CooltrainerM],
                [
                    ("Moss", CooltrainerM),
                    ("Fern", Lass),
                    ("Bramble", CooltrainerM),
                    ("Thorn", CooltrainerM),
                    ("Willow", Beauty),
                    ("Verdi", CooltrainerM),
                ]
            ),
            [DamageType.Ice] = new(
                [CooltrainerM, CooltrainerF],
                [
                    ("Rime", CooltrainerF),
                    ("Frost", CooltrainerM),
                    ("Sleet", CooltrainerM),
                    ("Icarus", CooltrainerM),
                    ("Neve", CooltrainerF),
                    ("Boreal", CooltrainerM),
                ]
            ),
            [DamageType.Fighting] = new(
                [Blackbelt, CueBall, CooltrainerF],
                [
                    ("Bram", Blackbelt),
                    ("Knox", CueBall),
                    ("Tora", CooltrainerF),
                    ("Kaito", Blackbelt),
                    ("Brawn", CueBall),
                    ("Ryker", Blackbelt),
                ]
            ),
            [DamageType.Poison] = new(
                [Juggler, Tamer, Beauty],
                [
                    ("Nox", Juggler),
                    ("Vesna", Beauty),
                    ("Venn", Juggler),
                    ("Toxa", Beauty),
                    ("Morrow", Tamer),
                    ("Bane", Tamer),
                ]
            ),
            [DamageType.Ground] = new(
                [Hiker, Tamer, CooltrainerF],
                [
                    ("Sandor", Hiker),
                    ("Marl", Hiker),
                    ("Dune", CooltrainerF),
                    ("Terra", CooltrainerF),
                    ("Loam", Hiker),
                    ("Quarrick", Tamer),
                ]
            ),
            [DamageType.Flying] = new(
                [BirdKeeper, JrTrainerF],
                [
                    ("Swift", BirdKeeper),
                    ("Wren", JrTrainerF),
                    ("Gale", JrTrainerF),
                    ("Aero", BirdKeeper),
                    ("Zephyra", JrTrainerF),
                    ("Cirrus", BirdKeeper),
                ]
            ),
            [DamageType.Psychic] = new(
                [Psychic, Channeler],
                [
                    ("Mirren", Channeler),
                    ("Enigma", Psychic),
                    ("Mesmer", Psychic),
                    ("Kismet", Channeler),
                    ("Oracle", Channeler),
                    ("Solace", Psychic),
                ]
            ),
            [DamageType.Bug] = new(
                [BugCatcher, Lass],
                [
                    ("Cricket", BugCatcher),
                    ("Aria", Lass),
                    ("Weevil", BugCatcher),
                    ("Mantid", BugCatcher),
                    ("Chryssa", Lass),
                    ("Hollis", BugCatcher),
                ]
            ),
            [DamageType.Rock] = new(
                [Hiker, Pokemaniac, CooltrainerF],
                [
                    ("Slate", Pokemaniac),
                    ("Garnet", CooltrainerF),
                    ("Cragg", Hiker),
                    ("Boulder", Hiker),
                    ("Sienna", CooltrainerF),
                    ("Basalt", Pokemaniac),
                ]
            ),
            [DamageType.Ghost] = new(
                [Channeler, Gentleman],
                [
                    ("Grimm", Gentleman),
                    ("Hesper", Channeler),
                    ("Fenwick", Gentleman),
                    ("Wraith", Channeler),
                    ("Lumen", Channeler),
                    ("Shade", Gentleman),
                ]
            ),
            [DamageType.Dragon] = new(
                [Tamer, CooltrainerM, CooltrainerF],
                [
                    ("Drago", Tamer),
                    ("Tiamat", CooltrainerF),
                    ("Draken", CooltrainerM),
                    ("Wyverna", CooltrainerF),
                    ("Ryu", CooltrainerM),
                    ("Vesper", CooltrainerF),
                ]
            ),
        },
        Others: new(
            [CooltrainerM, CooltrainerF, Gambler],
            [
                ("Marsh", Gambler),
                ("Quill", CooltrainerM),
                ("Sable", CooltrainerF),
                ("Vale", CooltrainerF),
                ("Rex", Gambler),
                ("Nova", CooltrainerF),
            ]
        ),
        Leader: new("leader", 99),
        // pokered engine/battle/read_trainer_party.asm, .LastLoop.
        PrizeMoney: (trainer, lastLevel) => trainer.BaseMoney * lastLevel
    );
}
