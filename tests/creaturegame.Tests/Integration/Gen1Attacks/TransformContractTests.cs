using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Integration.Gen1Attacks;

/// <summary>
/// Transform (Gen 1): the user becomes a copy of the target — its types, the four non-HP battle stats,
/// current stat stages, SpeciesId, base Speed (crit rate) and full moveset (each copied move at 5 PP).
/// HP, MaxHP and level stay the user's. The change is undone when the battle ends (and on the next battle
/// boundary's <see cref="Creature.ResetBattleState"/>), so it never leaks into the permanent Creature.
/// Haze does NOT revert it mid-battle — Gen 1's HazeEffect_ explicitly preserves the TRANSFORMED bit.
/// </summary>
[Collection(MovesCollection.Name)]
public class TransformContractTests(MovesFixture moves) : Gen1MoveContract(moves)
{
    [Fact]
    public async Task TransformCopiesTheTargetsTypesAndNonHpStatsButKeepsOwnHp()
    {
        var attacker = TestCreatures.Make(
            "A",
            type1: DamageType.Normal,
            type2: null,
            hp: 300,
            attack: 50,
            defense: 50,
            special: 50,
            speed: 50
        );
        var target = TestCreatures.Make(
            "B",
            type1: DamageType.Water,
            type2: DamageType.Ice,
            hp: 120,
            attack: 222,
            defense: 188,
            special: 199,
            speed: 175
        );
        target.SpeciesId = 134; // Vaporeon — Transform copies the species id (it drives the client sprite morph)

        var result = await new MoveScenario()
            .Attacker(attacker)
            .Defender(target)
            .Use(Move("transform"));

        Assert.False(result.Has<DamageDealt>(), "Transform deals no damage");
        Assert.NotNull(result.First<TransformedInto>());
        // The copied species id rides on the event (the client morphs the transforming sprite to it) and is
        // applied to the user.
        Assert.Equal(134, result.First<TransformedInto>()!.IntoSpeciesId);
        Assert.Equal(134, attacker.SpeciesId);
        // Transform is self-affecting: it must never apply a status to the foe (guards the pre-handler
        // TryApplyStatus path — the StatusEffect==None data pin's behavioural twin).
        Assert.Equal(StatusCondition.None, result.Defender.Battle.Status);

        // Types and the four non-HP stats are now the target's.
        Assert.Equal(DamageType.Water, attacker.Type1);
        Assert.Equal(DamageType.Ice, attacker.Type2);
        Assert.Equal(222, attacker.Attributes.Attack);
        Assert.Equal(188, attacker.Attributes.Defense);
        Assert.Equal(199, attacker.Attributes.Special);
        Assert.Equal(175, attacker.Attributes.Speed);

        // HP and MaxHP are the user's own — Transform never copies them.
        Assert.Equal(300, attacker.Attributes.MaxHP);
        Assert.Equal(300, attacker.Attributes.HP);
    }

    [Fact]
    public async Task TransformCopiesTheTargetsMovesetAtFivePp()
    {
        var attacker = TestCreatures.Make("A");
        var target = TestCreatures.Make("B");
        target.AddAttack(Move("tackle")); // PP 35 → capped to 5
        target.AddAttack(Move("swords-dance")); // PP 30 → capped to 5

        var result = await new MoveScenario()
            .Attacker(attacker)
            .Defender(target)
            .Use(Move("transform"));

        var copied = result.Attacker.MoveSet;
        Assert.Equal(new[] { "tackle", "swords-dance" }, copied.Select(m => m.Base.Name));
        Assert.All(copied, m => Assert.Equal(5, m.PowerPointsCurrent));
        // It's a copy, not the same wrapper instance — spending the user's PP must not touch the target's.
        Assert.NotSame(target.MoveSet[0], copied[0]);
    }

    [Fact]
    public async Task TransformCopiesTheTargetsStatStagesIndependently()
    {
        var attacker = TestCreatures.Make("A");
        var target = TestCreatures.Make("B");
        target.Battle.Stages.RaiseAttack(2);
        target.Battle.Stages.RaiseSpeed(-1);

        var result = await new MoveScenario()
            .Attacker(attacker)
            .Defender(target)
            .Use(Move("transform"));

        Assert.Equal(2, result.Attacker.Battle.Stages.Attack);
        Assert.Equal(-1, result.Attacker.Battle.Stages.Speed);

        // The copy is independent — raising the user's stage doesn't bleed back into the target.
        result.Attacker.Battle.Stages.RaiseAttack(1);
        Assert.Equal(3, result.Attacker.Battle.Stages.Attack);
        Assert.Equal(2, target.Battle.Stages.Attack);
    }

    // pokered CriticalHitTest reads the current species' base Speed, and Transform copies the species.
    [Fact]
    public async Task TransformCritsAtTheTargetsBaseSpeedAndRevertsAfterwards()
    {
        var ditto = TestCreatures.Make("Ditto");
        ditto.BaseSpeed = 48;
        var jolteon = TestCreatures.Make("Jolteon");
        jolteon.BaseSpeed = 130;
        var tackle = Move("tackle");
        var rules = Gen1BattleRules.Instance;
        double dittoRate = rules.GetCritChance(ditto, tackle);

        await new MoveScenario().Attacker(ditto).Defender(jolteon).Use(Move("transform"));

        Assert.Equal(rules.GetCritChance(jolteon, tackle), rules.GetCritChance(ditto, tackle));
        ditto.ResetBattleState();
        Assert.Equal(48, ditto.BaseSpeed);
        Assert.Equal(dittoRate, rules.GetCritChance(ditto, tackle));
    }

    // pokered awards Stat Exp from wEnemyMonBaseStats, which Transform never touches.
    [Fact]
    public async Task ATransformedFoeYieldsItsOwnBaseSpeedAsStatExp()
    {
        var foeDitto = TestCreatures.Make("Ditto");
        foeDitto.BaseSpeed = 48;
        var jolteon = TestCreatures.Make("Jolteon");
        jolteon.BaseSpeed = 130;

        await new MoveScenario().Attacker(foeDitto).Defender(jolteon).Use(Move("transform"));
        Assert.Equal(130, foeDitto.BaseSpeed);

        jolteon.GainStatExp(foeDitto, yieldDivisor: 1);

        Assert.Equal(48, jolteon.ExpSpeed);
    }

    [Fact]
    public async Task ResettingBattleStateRevertsATransform()
    {
        // Guards the battle-boundary reset: ResetBattleState() must restore the original identity
        // (types, stats, moveset) before swapping in a fresh BattleState, or the copied identity leaks
        // into the permanent half of a reused Creature.
        var attacker = TestCreatures.Make("A", type1: DamageType.Normal, attack: 50);
        attacker.AddAttack(Move("pound"));
        var target = TestCreatures.Make("B", type1: DamageType.Ghost, attack: 200);
        target.AddAttack(Move("tackle"));

        var result = await new MoveScenario()
            .Attacker(attacker)
            .Defender(target)
            .Use(Move("transform"));
        Assert.Equal(DamageType.Ghost, attacker.Type1); // transformed
        Assert.Equal(200, attacker.Attributes.Attack);

        attacker.ResetBattleState();

        Assert.Equal(DamageType.Normal, attacker.Type1); // reverted, not orphaned
        Assert.Equal(50, attacker.Attributes.Attack);
        // The harness adds "transform" to the attacker when it's used, so the pre-Transform moveset
        // snapshot (restored here) is the original "pound" plus that "transform" slot — Tackle (copied
        // from the target) is gone.
        Assert.Equal(new[] { "pound", "transform" }, attacker.MoveSet.Select(m => m.Base.Name));
    }

    [Fact]
    public async Task HazeDoesNotRevertATransform()
    {
        // Gen 1's HazeEffect_ resets stat mods and volatile statuses but explicitly preserves the
        // TRANSFORMED bit — unlike a battle-boundary ResetBattleState() (see the test above), a
        // mid-battle Haze must leave an active Transform alone.
        var attacker = TestCreatures.Make("A", type1: DamageType.Normal, attack: 50);
        attacker.AddAttack(Move("pound"));
        var target = TestCreatures.Make("B", type1: DamageType.Ghost, attack: 200);
        target.AddAttack(Move("tackle"));

        await new MoveScenario().Attacker(attacker).Defender(target).Use(Move("transform"));
        Assert.Equal(DamageType.Ghost, attacker.Type1); // transformed

        attacker.ResetForHaze(Gen1BattleRules.Instance.HazeClearedStates, HazeStatusCure.None);

        Assert.Equal(DamageType.Ghost, attacker.Type1); // NOT reverted by Haze
        Assert.Equal(200, attacker.Attributes.Attack);
    }

    [Fact]
    public async Task TransformRevertsWhenTheBattleEnds()
    {
        // Player transforms into the enemy on turn 1 (copying its Water type, 200 Attack and Quick
        // Attack), then on turn 2 the copied Quick Attack — now backed by the enemy's 200 Attack —
        // finishes the near-dead enemy. When the battle ends the player's identity must revert to its
        // original Normal type / 60 Attack / lone Transform move — never leaking the enemy's identity.
        //
        // Determinism: the battle RNG is seeded AND the player's Defense is pinned. Defense is otherwise
        // left to the random DV roll in CalculateStats, and the enemy's Quick Attack has +1 priority, so
        // an unpinned low-Defense roll let the enemy one-shot the 500-HP player on turn 1 before it could
        // Transform — the source of this test's former ~1-in-5 flake. The enemy is Water (not Ghost): a
        // Ghost enemy is immune to the copied Normal-type Quick Attack (0×), so the old test only "won"
        // by stalling ~40 turns until the enemy fainted on its own Struggle recoil — a false premise.
        var player = new Creature("Player") { Level = 50, Type1 = DamageType.Normal };
        player.CalculateStats();
        player.Attributes.HP = player.Attributes.MaxHP = 500;
        player.Attributes.Attack = 60;
        player.Attributes.Defense = 100; // pin: don't let the +1-priority enemy randomly OHKO the player
        player.Attributes.Speed = 250; // outspeed so Transform lands first
        player.AddAttack(Move("transform"));

        var enemy = new Creature("Enemy") { Level = 50, Type1 = DamageType.Water };
        enemy.CalculateStats();
        enemy.Attributes.HP = enemy.Attributes.MaxHP = 6;
        enemy.Attributes.Attack = 200;
        enemy.Attributes.Defense = 10;
        enemy.Attributes.Speed = 1;
        enemy.AddAttack(Move("quick-attack")); // priority move the player copies and then KOs with

        var emitter = new RecordingEmitter();
        var battle = new Battle(
            player,
            enemy,
            Gen1TypeChart.Instance,
            AutoSelectInput.Instance,
            AutoSelectInput.Instance,
            new BattleOptions
            {
                Rules = NoVarianceNoCritHitRules.Instance,
                Emitter = emitter,
                Rng = new SeededRandomSource(0),
            }
        );
        await battle.StartFightAsync();

        Assert.NotNull(emitter.Of<TransformedInto>().FirstOrDefault());
        Assert.False(enemy.IsAlive());

        // Identity restored at battle end.
        Assert.Equal(DamageType.Normal, player.Type1);
        Assert.Equal(60, player.Attributes.Attack);
        Assert.Equal(new[] { "transform" }, player.MoveSet.Select(m => m.Base.Name));
        Assert.Null(player.Battle.OriginalIdentity);
        // HP was never copied — the player keeps its own (minus whatever the enemy managed to deal).
        Assert.Equal(500, player.Attributes.MaxHP);
    }

    // pokered core.asm:4067, :4099: a player crit reads the party stats, which Transform never touches.
    [Theory]
    [InlineData("pound", false, 22)]
    [InlineData("pound", true, 69)]
    [InlineData("confusion", false, 18)]
    [InlineData("confusion", true, 44)]
    public async Task ATransformedPlayerCritsWithItsOriginalStats(
        string move,
        bool altRules,
        int expected
    )
    {
        var player = CritMon("Player", 9999, attack: 60, defense: 100, special: 80, speed: 200);
        player.AddAttack(Move("transform"));
        var enemy = CritMon("Enemy", 60, attack: 200, defense: 100, special: 200, speed: 1);
        foreach (var name in new[] { "splash", "pound", "confusion" })
            enemy.AddAttack(Move(name));

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("transform", move),
            new ScriptedInput("splash"),
            new CritEveryHitRules(altRules)
        );

        Assert.Equal(expected, log.FirstDamage("Player", move));
    }

    // pokered core.asm:4173, :4205: a crit on the player reads its party Defense and Special.
    [Theory]
    [InlineData("pound", false, 69)]
    [InlineData("pound", true, 24)]
    [InlineData("confusion", false, 62)]
    [InlineData("confusion", true, 44)]
    public async Task ACritOnATransformedPlayerReadsItsOriginalStats(
        string move,
        bool altRules,
        int expected
    )
    {
        var player = CritMon("Player", 9999, attack: 100, defense: 50, special: 70, speed: 200);
        player.AddAttack(Move("transform"));
        var enemy = CritMon("Enemy", 60, attack: 100, defense: 150, special: 100, speed: 1);
        enemy.AddAttack(Move(move));

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("transform", move),
            new ScriptedInput(move),
            new CritEveryHitRules(altRules)
        );

        Assert.Equal(expected, log.FirstDamage("Enemy", move));
    }

    // pokered GetEnemyMonStat: the target's base stats and DVs, the enemy's level, no Stat Exp (74, not 151).
    [Theory]
    [InlineData("pound", false, 12)]
    [InlineData("pound", true, 22)]
    [InlineData("confusion", false, 14)]
    [InlineData("confusion", true, 28)]
    public async Task ATransformedEnemyCritsWithTheTargetsBaseStatsAtItsOwnLevel(
        string move,
        bool altRules,
        int expected
    )
    {
        var log = await TransformedEnemyBattle(move, altRules);

        Assert.Equal(expected, log.FirstDamage("Enemy", move));
    }

    [Theory]
    [InlineData("pound", false, 70)]
    [InlineData("pound", true, 35)]
    [InlineData("confusion", false, 91)]
    [InlineData("confusion", true, 44)]
    public async Task ACritOnATransformedEnemyReadsItsRecomputedStats(
        string move,
        bool altRules,
        int expected
    )
    {
        var log = await TransformedEnemyBattle(move, altRules);

        Assert.Equal(expected, log.FirstDamage("Player", move));
    }

    // pokered copies the target's current species and DVs: the enemy's own 50/5 Attack (38), not the player's 100/15 (74).
    [Theory]
    [InlineData(false, 9)]
    [InlineData(true, 18)]
    public async Task TransformingIntoATransformedTargetCopiesWhatItCopied(
        bool altRules,
        int expected
    )
    {
        var player = CritMon("Player", 9999, attack: 100, defense: 100, special: 100, speed: 200);
        (player.BaseAttack, player.DvAttack) = (100, 15);
        player.AddAttack(Move("transform"));
        var enemy = CritMon(
            "Enemy",
            120,
            attack: 80,
            defense: 100,
            special: 100,
            speed: 1,
            level: 30
        );
        (enemy.BaseAttack, enemy.DvAttack, enemy.BaseDefense, enemy.DvDefense) = (50, 5, 100, 15);
        enemy.AddAttack(Move("transform"));
        enemy.AddAttack(Move("pound"));

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("transform", "pound"),
            new ScriptedInput("transform", "pound"),
            new CritEveryHitRules(altRules)
        );

        Assert.Equal(expected, log.FirstDamage("Enemy", "pound"));
    }

    // The second Transform replaces the record: the bench's 100/15 Attack (74), not the lead's 50/5 (38).
    [Theory]
    [InlineData(false, 17)]
    [InlineData(true, 22)]
    public async Task ASecondTransformRecomputesFromTheNewTarget(bool altRules, int expected)
    {
        var lead = CritMon("Lead", 9999, attack: 100, defense: 100, special: 100, speed: 100);
        (lead.BaseAttack, lead.DvAttack) = (50, 5);
        lead.AddAttack(Move("splash"));
        lead.AddAttack(Move("transform"));
        var bench = CritMon("Bench", 9999, attack: 100, defense: 100, special: 100, speed: 100);
        (bench.BaseAttack, bench.DvAttack, bench.BaseDefense, bench.DvDefense) = (100, 15, 100, 15);
        bench.AddAttack(Move("splash"));
        bench.AddAttack(Move("pound"));
        var party = new Party(lead);
        party.Add(bench);
        var enemy = CritMon(
            "Enemy",
            120,
            attack: 100,
            defense: 100,
            special: 100,
            speed: 200,
            level: 30
        );
        enemy.AddAttack(Move("transform"));

        var log = await FullBattle.Fight(
            lead,
            enemy,
            new ScriptedInput("splash", "pound").TurnPlan(null, 1, null),
            new ScriptedInput("transform", "transform", "pound"),
            new CritEveryHitRules(altRules),
            playerParty: party
        );

        Assert.Equal(expected, log.FirstDamage("Enemy", "pound"));
    }

    [Theory]
    [InlineData(false, 5)]
    [InlineData(true, 7)]
    public async Task TheSeamSetsEachCopiedMovesPp(bool alt, int expected)
    {
        var (player, enemy) = TransformPair();
        int[] pp = [];

        await TransformBattle(
            player,
            enemy,
            new CopyingMoveRules
            {
                TransformPp = alt ? CopyingMoveRules.Alt.TransformedMovePp(Move("tackle")) : null,
            },
            e =>
            {
                if (e is TransformedInto { CreatureName: "Player" })
                    pp = player.MoveSet.Select(m => m.PowerPointsCurrent).ToArray();
            }
        );

        Assert.Equal(new[] { expected, expected }, pp);
        Assert.True(Move("tackle").PowerPointsMax > expected);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AnAltProfileTransformFailsOnATransformedTarget(bool alt)
    {
        var (player, enemy) = TransformPair();
        enemy.AddAttack(Move("transform"));

        var log = await TransformBattle(
            player,
            enemy,
            new CopyingMoveRules
            {
                TransformFailsOnTransformed = alt
                    ? CopyingMoveRules.Alt.TransformFailsOnTransformedTarget
                    : null,
            },
            enemyFirst: "transform"
        );

        Assert.Single(log.Of<TransformedInto>(), e => e.CreatureName == "Enemy");
        Assert.Equal(!alt, log.Of<TransformedInto>().Any(e => e.CreatureName == "Player"));
        Assert.Equal(alt, log.Of<MoveFailed>().Any());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TheSeamPicksTheLineOfAFailedTransform(bool alt)
    {
        var (player, enemy) = TransformPair();
        enemy.AddAttack(Move("transform"));

        var log = await TransformBattle(
            player,
            enemy,
            new CopyingMoveRules
            {
                TransformFailsOnTransformed = true,
                FailureLine = alt ? CopyingMoveRules.Alt.CopyingMoveFailureAnnouncement : null,
            },
            enemyFirst: "transform"
        );

        Assert.Equal(!alt, log.Of<MoveFailed>().Any());
        Assert.Equal(alt, log.Of<MoveDidntAffect>().Any());
    }

    // None is Gen 1's full copy; each other row drops one trait, which must stay the user's own.
    [Theory]
    [InlineData(TransformCopiedTraits.None)]
    [InlineData(TransformCopiedTraits.Species)]
    [InlineData(TransformCopiedTraits.Types)]
    [InlineData(TransformCopiedTraits.Stats)]
    [InlineData(TransformCopiedTraits.Stages)]
    [InlineData(TransformCopiedTraits.Moves)]
    public async Task TheSeamDecidesWhatTransformCopies(TransformCopiedTraits dropped)
    {
        var (player, enemy) = TransformPair();
        enemy.AddAttack(Move("swords-dance"));
        var own = TraitsOf(player);
        Traits? target = null;
        Traits? copied = null;

        await TransformBattle(
            player,
            enemy,
            new CopyingMoveRules
            {
                TransformTraits =
                    dropped == TransformCopiedTraits.None
                        ? null
                        : TransformCopiedTraits.All & ~dropped,
            },
            e =>
            {
                if (e is not TransformedInto { CreatureName: "Player" })
                    return;
                copied = TraitsOf(player);
                target = TraitsOf(enemy);
            },
            enemyFirst: "swords-dance"
        );

        Assert.NotNull(target);
        var expected = new Traits(
            dropped == TransformCopiedTraits.Species ? own.Species : target.Species,
            dropped == TransformCopiedTraits.Types ? own.Types : target.Types,
            dropped == TransformCopiedTraits.Stats ? own.Stats : target.Stats,
            dropped == TransformCopiedTraits.Stages ? own.AttackStage : target.AttackStage,
            dropped == TransformCopiedTraits.Moves ? own.Moves : target.Moves
        );
        Assert.Equal(expected, copied);
    }

    private sealed record Traits(
        (int Id, int BaseSpeed) Species,
        (DamageType? Type1, DamageType? Type2) Types,
        (int Attack, int Defense, int Special, int Speed) Stats,
        int AttackStage,
        string Moves
    );

    private static Traits TraitsOf(Creature c) =>
        new(
            (c.SpeciesId, c.BaseSpeed),
            (c.Type1, c.Type2),
            (c.Attributes.Attack, c.Attributes.Defense, c.Attributes.Special, c.Attributes.Speed),
            c.Battle.Stages.Attack,
            string.Join(",", c.MoveSet.Select(m => m.Base.Name))
        );

    // The enemy moves first, so the player transforms into what it became that turn.
    private (Creature Player, Creature Enemy) TransformPair()
    {
        var player = TestCreatures.Make("Player", hp: 9999, attack: 999, speed: 1);
        player.AddAttack(Move("transform"));
        player.AddAttack(Move("tackle"));
        var enemy = TestCreatures.Make(
            "Enemy",
            hp: 150,
            defense: 20,
            speed: 200,
            type1: DamageType.Water,
            baseSpeed: 45
        );
        enemy.SpeciesId = 9;
        enemy.AddAttack(Move("tackle"));
        enemy.AddAttack(Move("splash"));
        return (player, enemy);
    }

    private static Task<RecordingEmitter> TransformBattle(
        Creature player,
        Creature enemy,
        IBattleRules rules,
        Action<BattleEvent>? onEvent = null,
        string enemyFirst = "splash"
    ) =>
        FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("transform", "tackle"),
            new ScriptedInput(enemyFirst, "tackle"),
            rules,
            onEvent: onEvent
        );

    // The target has Stat Exp and a higher level: Attack and Defense 151 and Special 126, recomputed as 74 and 59.
    private async Task<RecordingEmitter> TransformedEnemyBattle(string move, bool altRules)
    {
        var player = new Creature("Player")
        {
            Level = 50,
            Type1 = DamageType.Water,
            BaseAttack = 100,
            BaseDefense = 100,
            BaseSpecial = 80,
            DvAttack = 15,
            DvDefense = 15,
            DvSpecial = 10,
            ExpAttack = 65535,
            ExpDefense = 65535,
            ExpSpecial = 65535,
        };
        player.CalculateStats();
        player.Attributes.MaxHP = player.Attributes.HP = 9999;
        player.Attributes.Speed = 100;
        player.AddAttack(Move("splash"));
        player.AddAttack(Move(move));
        Assert.Equal(
            (151, 151, 126),
            (player.Attributes.Attack, player.Attributes.Defense, player.Attributes.Special)
        );

        var enemy = TestCreatures.Make("Enemy", level: 30, hp: 120, speed: 200);
        enemy.AddAttack(Move("transform"));

        return await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("splash", move),
            new ScriptedInput("transform", move),
            new CritEveryHitRules(altRules)
        );
    }

    private Creature CritMon(
        string name,
        int hp,
        int attack,
        int defense,
        int special,
        int speed,
        int level = 50
    ) =>
        TestCreatures.Make(
            name,
            level: level,
            type1: DamageType.Water,
            hp: hp,
            attack: attack,
            defense: defense,
            special: special,
            speed: speed
        );

    private sealed class CritEveryHitRules(bool altRules) : NoVarianceNoCritHitRules
    {
        public override double GetCritChance(Creature a, Attack m) => 1.0;

        public override int GetSecondaryEffectChance(Attack m, SecondaryEffectKind e) => 0;

        public override int CritStat(Creature creature, StageStat stat, BattleSide side) =>
            altRules
                ? TestAltProfile.Instance.BattleRules.CritStat(creature, stat, side)
                : base.CritStat(creature, stat, side);
    }
}
