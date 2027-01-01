using creaturegame.Attacks;
using creaturegame.Combat;

namespace creaturegame.Generations;

/// <summary>Red and Blue's path (<c>ENCOUNTER_DESIGN.md</c> §10).</summary>
internal static class Gen1StoryFlow
{
    private const int Caterpie = 10;
    private const int Metapod = 11;
    private const int Butterfree = 12;
    private const int Weedle = 13;
    private const int Kakuna = 14;
    private const int Beedrill = 15;
    private const int Pidgey = 16;
    private const int Pidgeotto = 17;
    private const int Rattata = 19;
    private const int Spearow = 21;
    private const int Ekans = 23;
    private const int Pikachu = 25;
    private const int Sandshrew = 27;
    private const int NidoranF = 29;
    private const int NidoranM = 32;
    private const int Clefairy = 35;
    private const int Jigglypuff = 39;
    private const int Zubat = 41;
    private const int Oddish = 43;
    private const int Paras = 46;
    private const int Abra = 63;
    private const int Kadabra = 64;
    private const int Bellsprout = 69;
    private const int Geodude = 74;
    private const int Onix = 95;
    private const int Starmie = 121;
    private const int BubbleBeam = 61;
    private const int Bide = 117;
    private const int Potion = 17;
    private const int FullHeal = 27;

    // pokered data/wild/probabilities.asm, out of 256.
    private static readonly int[] SlotWeights = [51, 51, 39, 25, 25, 25, 13, 13, 11, 3];

    // pokered engine/battle/core.asm: trainer DVs $98 and $88.
    private static readonly TrainerDvs Trainer = new(
        Hp: 8,
        Attack: 9,
        Defense: 8,
        Speed: 8,
        Special: 8
    );

    // Design: ENCOUNTER_DESIGN.md §10, Leader items.
    private static IReadOnlyList<TrainerItem> FullHealAnd(int potion) =>
        [
            new(FullHeal, Count: 1, new TrainerItemTrigger.Statused()),
            new(potion, Count: 1, new TrainerItemTrigger.HpBelow(4), ChancePercent: 50),
        ];

    // pokered data/wild/maps: Route1, Route22, Route2 and ViridianForest, Red then Blue.
    private static readonly IReadOnlyList<WildSlot> Route1 = Slots([
        (Pidgey, 3),
        (Rattata, 3),
        (Rattata, 3),
        (Rattata, 2),
        (Pidgey, 2),
        (Pidgey, 3),
        (Pidgey, 3),
        (Rattata, 4),
        (Pidgey, 4),
        (Pidgey, 5),
    ]);

    private static readonly IReadOnlyList<WildSlot> Route22 =
    [
        .. Slots(Route22For(NidoranM, NidoranF)),
        .. Slots(Route22For(NidoranF, NidoranM)),
    ];

    private static readonly IReadOnlyList<WildSlot> Route2 =
    [
        .. Slots(Route2For(Weedle)),
        .. Slots(Route2For(Caterpie)),
    ];

    private static readonly IReadOnlyList<WildSlot> Forest =
    [
        .. Slots(ForestFor(Weedle, Kakuna, Caterpie, Metapod)),
        .. Slots(ForestFor(Caterpie, Metapod, Weedle, Kakuna)),
    ];

    private static readonly DamageType[] Route1Types = [DamageType.Normal, DamageType.Flying];

    private static readonly DamageType[] Route22Types =
    [
        DamageType.Normal,
        DamageType.Poison,
        DamageType.Flying,
    ];

    private static readonly DamageType[] Route2Types =
    [
        DamageType.Normal,
        DamageType.Flying,
        DamageType.Bug,
    ];

    private static readonly DamageType[] ForestTypes =
    [
        DamageType.Bug,
        DamageType.Poison,
        DamageType.Electric,
    ];

    // pokered data/wild/maps: Route3, MtMoon1F, MtMoonB1F, MtMoonB2F, Route4, Route24 and Route25, Red then Blue.
    private static readonly IReadOnlyList<WildSlot> Route3 = Slots([
        (Pidgey, 6),
        (Spearow, 5),
        (Pidgey, 7),
        (Spearow, 6),
        (Spearow, 7),
        (Pidgey, 8),
        (Spearow, 8),
        (Jigglypuff, 3),
        (Jigglypuff, 5),
        (Jigglypuff, 7),
    ]);

    private static readonly IReadOnlyList<WildSlot> MtMoon1F = Slots([
        (Zubat, 8),
        (Zubat, 7),
        (Zubat, 9),
        (Geodude, 8),
        (Zubat, 6),
        (Zubat, 10),
        (Geodude, 10),
        (Paras, 8),
        (Zubat, 11),
        (Clefairy, 8),
    ]);

    private static readonly IReadOnlyList<WildSlot> MtMoonB1F = Slots([
        (Zubat, 8),
        (Zubat, 7),
        (Geodude, 7),
        (Geodude, 8),
        (Zubat, 9),
        (Paras, 10),
        (Zubat, 10),
        (Zubat, 11),
        (Clefairy, 9),
        (Geodude, 9),
    ]);

    private static readonly IReadOnlyList<WildSlot> MtMoonB2F = Slots([
        (Zubat, 9),
        (Geodude, 9),
        (Zubat, 10),
        (Geodude, 10),
        (Zubat, 11),
        (Paras, 10),
        (Paras, 12),
        (Clefairy, 10),
        (Zubat, 12),
        (Clefairy, 12),
    ]);

    private static readonly IReadOnlyList<WildSlot> Route4 =
    [
        .. Slots(Route4For(Ekans)),
        .. Slots(Route4For(Sandshrew)),
    ];

    private static readonly IReadOnlyList<WildSlot> Route24 =
    [
        .. Slots(Route24For(Weedle, Kakuna, Oddish)),
        .. Slots(Route24For(Caterpie, Metapod, Bellsprout)),
    ];

    private static readonly IReadOnlyList<WildSlot> Route25 =
    [
        .. Slots(Route25For(Weedle, Kakuna, Oddish, Metapod, Caterpie)),
        .. Slots(Route25For(Caterpie, Metapod, Bellsprout, Kakuna, Weedle)),
    ];

    // pokered: BrockData, MistyData, LoneMoves; scripts/*Gym.asm for the TMs.
    private static readonly StoryLeg PalletToPewter = new(
        LandName: "Pallet Town to Pewter City",
        Opening:
        [
            new(
                "route-1-tall-grass",
                "Route 1 - Tall Grass",
                Route1Types,
                Route1,
                [Pidgey, Rattata]
            ),
            new("route-1-ledges", "Route 1 - Ledges", Route1Types, Route1, [Pidgey, Rattata]),
        ],
        Middle:
        [
            new(
                "route-22-behind-the-tree",
                "Route 22 - Behind the Tree",
                Route22Types,
                Route22,
                [NidoranM, NidoranF]
            ),
            new("route-22-by-the-pond", "Route 22 - By the Pond", Route22Types, Route22, [Spearow]),
            new("route-2-brush", "Route 2 - Brush", Route2Types, Route2, [Weedle, Caterpie]),
            new("route-2-city-edge", "Route 2 - City Edge", Route2Types, Route2, [Pidgey]),
        ],
        Closing:
        [
            new(
                "viridian-forest-undergrowth",
                "Viridian Forest - Undergrowth",
                ForestTypes,
                Forest,
                [Butterfree, Beedrill]
            ),
            new(
                "viridian-forest-deep-woods",
                "Viridian Forest - Deep Woods",
                ForestTypes,
                Forest,
                [Pikachu]
            ),
        ],
        Lengths: [new(2, 20), new(3, 60), new(4, 20)],
        FirstBossLevel: 7,
        LastBossLevel: 12,
        Gym: new(
            "pewter-gym",
            "Pewter Gym",
            [DamageType.Rock, DamageType.Ground],
            "boulder-badge",
            new StoryLeader(
                "Brock",
                Onix,
                Level: 14,
                SignatureMoveId: Bide,
                SignatureSlot: 2,
                MachineMoveId: Bide,
                Trainer,
                Items: []
            )
        )
    );

    private static readonly StoryLeg PewterToCerulean = new(
        LandName: "Pewter City to Cerulean City",
        Opening:
        [
            new(
                "route-3-grassy-slope",
                "Route 3 - Grassy Slope",
                [DamageType.Flying, DamageType.Normal],
                Route3,
                [Spearow, Pidgey]
            ),
            new(
                "route-3-trainers-row",
                "Route 3 - Trainers' Row",
                [DamageType.Normal, DamageType.Flying],
                Route3,
                [Jigglypuff]
            ),
        ],
        Middle:
        [
            new(
                "mt-moon-entrance-cave",
                "Mt. Moon - Entrance Cave",
                [DamageType.Rock, DamageType.Ground, DamageType.Poison],
                MtMoon1F,
                [Geodude]
            ),
            new(
                "mt-moon-winding-tunnels",
                "Mt. Moon - Winding Tunnels",
                [DamageType.Poison, DamageType.Flying, DamageType.Rock],
                MtMoonB1F,
                [Zubat]
            ),
            new(
                "mt-moon-mushroom-hollow",
                "Mt. Moon - Mushroom Hollow",
                [DamageType.Bug, DamageType.Grass, DamageType.Poison],
                MtMoonB1F,
                [Paras]
            ),
            new(
                "mt-moon-fossil-chamber",
                "Mt. Moon - Fossil Chamber",
                [DamageType.Normal, DamageType.Rock, DamageType.Poison],
                MtMoonB2F,
                [Clefairy]
            ),
        ],
        Closing:
        [
            new(
                "route-4-below-the-mountain",
                "Route 4 - Below the Mountain",
                [DamageType.Normal, DamageType.Poison, DamageType.Ground],
                Route4,
                [Ekans, Sandshrew]
            ),
            new(
                "route-24-nugget-bridge",
                "Route 24 - Nugget Bridge",
                [DamageType.Grass, DamageType.Bug, DamageType.Psychic],
                Route24,
                [Oddish, Bellsprout]
            ),
            new(
                "route-25-sea-cottage",
                "Route 25 - Sea Cottage",
                [DamageType.Psychic, DamageType.Bug, DamageType.Flying],
                Route25,
                [Kadabra, Pidgeotto]
            ),
        ],
        Lengths: [new(2, 20), new(3, 60), new(4, 20)],
        FirstBossLevel: 14,
        LastBossLevel: 18,
        Gym: new(
            "cerulean-gym",
            "Cerulean Gym",
            [DamageType.Water],
            "cascade-badge",
            new StoryLeader(
                "Misty",
                Starmie,
                Level: 21,
                SignatureMoveId: BubbleBeam,
                SignatureSlot: 2,
                MachineMoveId: BubbleBeam,
                Trainer,
                FullHealAnd(Potion)
            )
        )
    );

    public static readonly StoryFlow Instance = new([PalletToPewter, PewterToCerulean]);

    private static (int, int)[] Route22For(int common, int rare) =>
        [
            (Rattata, 3),
            (common, 3),
            (Rattata, 4),
            (common, 4),
            (Rattata, 2),
            (common, 2),
            (Spearow, 3),
            (Spearow, 5),
            (rare, 3),
            (rare, 4),
        ];

    private static (int, int)[] Route2For(int bug) =>
        [
            (Rattata, 3),
            (Pidgey, 3),
            (Pidgey, 4),
            (Rattata, 4),
            (Pidgey, 5),
            (bug, 3),
            (Rattata, 2),
            (Rattata, 5),
            (bug, 4),
            (bug, 5),
        ];

    private static (int, int)[] ForestFor(int bug, int cocoon, int rareBug, int rareCocoon) =>
        [
            (bug, 4),
            (cocoon, 5),
            (bug, 3),
            (bug, 5),
            (cocoon, 4),
            (cocoon, 6),
            (rareCocoon, 4),
            (rareBug, 3),
            (Pikachu, 3),
            (Pikachu, 5),
        ];

    private static (int, int)[] Route4For(int local) =>
        [
            (Rattata, 10),
            (Spearow, 10),
            (Rattata, 8),
            (local, 6),
            (Spearow, 8),
            (local, 10),
            (Rattata, 12),
            (Spearow, 12),
            (local, 8),
            (local, 12),
        ];

    private static (int, int)[] Route24For(int bug, int cocoon, int plant) =>
        [
            (bug, 7),
            (cocoon, 8),
            (Pidgey, 12),
            (plant, 12),
            (plant, 13),
            (Abra, 10),
            (plant, 14),
            (Pidgey, 13),
            (Abra, 8),
            (Abra, 12),
        ];

    private static (int, int)[] Route25For(
        int bug,
        int cocoon,
        int plant,
        int rareCocoon,
        int rareBug
    ) =>
        [
            (bug, 8),
            (cocoon, 9),
            (Pidgey, 13),
            (plant, 12),
            (plant, 13),
            (Abra, 12),
            (plant, 14),
            (Abra, 10),
            (rareCocoon, 7),
            (rareBug, 8),
        ];

    private static IReadOnlyList<WildSlot> Slots((int Species, int Level)[] slots) =>
        [.. slots.Select((s, i) => new WildSlot(s.Species, s.Level, SlotWeights[i]))];
}
