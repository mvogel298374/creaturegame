using creaturegame.Attacks;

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
    private const int Rattata = 19;
    private const int Spearow = 21;
    private const int Pikachu = 25;
    private const int NidoranF = 29;
    private const int NidoranM = 32;
    private const int Onix = 95;
    private const int Bide = 117;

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

    // pokered data/trainers/parties.asm (BrockData) and data/trainers/special_moves.asm (LoneMoves).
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
            new StoryLeader(
                "Brock",
                Onix,
                Level: 14,
                SignatureMoveId: Bide,
                SignatureSlot: 2,
                Trainer
            )
        )
    );

    public static readonly StoryFlow Instance = new([PalletToPewter]);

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

    private static IReadOnlyList<WildSlot> Slots((int Species, int Level)[] slots) =>
        [.. slots.Select((s, i) => new WildSlot(s.Species, s.Level, SlotWeights[i]))];
}
