using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Items;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Integration.Gen1Attacks;

/// <summary>Stored in-battle stats; GENERATION_SEAMS.md §2 (Stored stats).</summary>
[Collection(MovesCollection.Name)]
public class StoredStatContractTests(MovesFixture moves) : Gen1MoveContract(moves)
{
    [Theory]
    [InlineData(null, new[] { 50, 25, 12, 6 })]
    [InlineData(false, new[] { 50, 50, 50, 50 })]
    public async Task EachSwordsDanceAgainstABurnedFoeHalvesItsAttackAgain(
        bool? reapplies,
        int[] expected
    )
    {
        var player = Mon("Player", attack: 100, speed: 200, "ember", "swords-dance", "strength");
        var enemy = Mon("Enemy", attack: 100, speed: 1, "splash");
        var rules = new StoredStatRules { ReappliesFoePenalties = reapplies };

        var seen = await StoredAtEachTurnEnd(
            enemy,
            StageStat.Attack,
            player,
            enemy,
            new ScriptedInput("ember", "swords-dance", "swords-dance", "swords-dance", "strength"),
            rules
        );

        Assert.Equal(expected, seen.Take(4));
    }

    [Theory]
    [InlineData(null, 200)]
    [InlineData(false, 100)]
    public async Task ABurnedUsersSwordsDanceDropsItsOwnBurnPenalty(
        bool? rebuildsOnly,
        int expected
    )
    {
        var player = Mon("Player", attack: 100, speed: 200, "swords-dance", "strength");
        var enemy = Mon("Enemy", attack: 100, speed: 1, "splash");
        var rules = new StoredStatRules { RebuildsOnlyTheChangedStat = rebuildsOnly };

        var seen = await StoredAtEachTurnEnd(
            player,
            StageStat.Attack,
            player,
            enemy,
            new ScriptedInput("swords-dance", "strength"),
            rules,
            entry: StatusCondition.Burn
        );

        Assert.Equal(expected, seen[0]);
    }

    [Theory]
    [InlineData(null, new[] { 25, 6 })]
    [InlineData(false, new[] { 25, 25 })]
    public async Task AGrowlOnAParalysedFoeQuartersItsSpeedAgain(bool? reapplies, int[] expected)
    {
        var player = Mon("Player", attack: 100, speed: 200, "thunder-wave", "growl", "strength");
        var enemy = Mon("Enemy", attack: 100, speed: 100, "splash");
        var rules = new StoredStatRules { ReappliesFoePenalties = reapplies };

        var seen = await StoredAtEachTurnEnd(
            enemy,
            StageStat.Speed,
            player,
            enemy,
            new ScriptedInput("thunder-wave", "growl", "strength"),
            rules
        );

        Assert.Equal(expected, seen.Take(2));
    }

    [Theory]
    [InlineData(null, 249, 2)]
    [InlineData(false, 999, 1)]
    public async Task AParalysedCreatureAtAStagedMaxSpeedCanRaiseItOnceAFoeStatChangeRepenalisesIt(
        bool? reapplies,
        int speedAfterTurnOne,
        int raises
    )
    {
        // Agility rebuilds 500 x 2 to 999 without the penalty; the foe's Harden quarters it to 249 again.
        var player = Mon("Player", attack: 999, speed: 500, "agility", "strength");
        var enemy = Mon("Enemy", attack: 100, speed: 1, "harden");
        var rules = new StoredStatRules { ReappliesFoePenalties = reapplies };
        RecordingEmitter log = null!;

        var seen = await StoredAtEachTurnEnd(
            player,
            StageStat.Speed,
            player,
            enemy,
            new ScriptedInput("agility", "agility", "strength"),
            rules,
            entry: StatusCondition.Paralysis,
            onLog: l => log = l
        );

        Assert.Equal(speedAfterTurnOne, seen[0]);
        Assert.Equal(raises, log.Of<StatStageChanged>().Count(s => s.CreatureName == "Player"));
        Assert.Equal(
            raises == 1,
            log.Of<ButNothingHappened>().Any(b => b.CreatureName == "Player")
        );
    }

    [Theory]
    [InlineData(null, 100, "Player")]
    [InlineData(true, 25, "Enemy")]
    public async Task AParalysedHazeUserMovesAtFullSpeedAgain(
        bool? hazeReapplies,
        int expected,
        string firstOnTurnTwo
    )
    {
        var player = Mon("Player", attack: 999, speed: 100, "haze", "strength");
        var enemy = Mon("Enemy", attack: 100, speed: 50, "splash");
        var rules = new StoredStatRules { HazeReapplies = hazeReapplies };
        RecordingEmitter log = null!;

        var seen = await StoredAtEachTurnEnd(
            player,
            StageStat.Speed,
            player,
            enemy,
            new ScriptedInput("haze", "strength"),
            rules,
            entry: StatusCondition.Paralysis,
            onLog: l => log = l
        );

        Assert.Equal(StatusCondition.Paralysis, player.Battle.Status);
        Assert.Equal(expected, seen[0]);
        var moved = log.Of<MoveUsed>().ToList();
        Assert.Equal(["Enemy", "Player"], moved.Take(2).Select(m => m.AttackerName));
        Assert.Equal(firstOnTurnTwo, moved[2].AttackerName);
    }

    [Theory]
    [InlineData(null, 25)]
    [InlineData(true, 100)]
    public async Task ACreatureThatRestsOffParalysisKeepsItsQuarteredSpeed(
        bool? restRecomputes,
        int expected
    )
    {
        var player = Mon("Player", attack: 999, speed: 100, "rest", "strength");
        player.Attributes.HP = 100;
        var enemy = Mon("Enemy", attack: 100, speed: 50, "splash");
        var rules = new StoredStatRules { RestRecomputes = restRecomputes };

        var seen = await StoredAtEachTurnEnd(
            player,
            StageStat.Speed,
            player,
            enemy,
            new ScriptedInput("rest", "strength"),
            rules,
            entry: StatusCondition.Paralysis
        );

        Assert.Equal(expected, seen[0]);
    }

    [Theory]
    [InlineData(null, 100, 55)]
    [InlineData(StatusCureStoredStats.Recompute, 200, 108)]
    public async Task AParalyzeHealOnABoostedCreatureLeavesItsAttackUnstaged(
        StatusCureStoredStats? cure,
        int expected,
        int strengthDamage
    )
    {
        var player = Mon("Player", attack: 100, speed: 200, "swords-dance", "strength");
        var enemy = Mon("Enemy", attack: 100, speed: 1, "splash");
        var rules = new StoredStatRules { StatusCure = cure };
        var bag = new Bag();
        bag.Add(ParalyzeHeal.Id);
        RecordingEmitter log = null!;

        var seen = await StoredAtEachTurnEnd(
            player,
            StageStat.Attack,
            player,
            enemy,
            new MoveThenItemInput("swords-dance", ParalyzeHeal, "strength"),
            rules,
            entry: StatusCondition.Paralysis,
            bag: bag,
            onLog: l => log = l
        );

        Assert.Equal(StatusCondition.None, player.Battle.Status);
        Assert.Equal(2, player.Battle.Stages.Attack);
        Assert.Equal([200, expected], seen.Take(2));
        Assert.Equal(strengthDamage, FirstHit(log, "Player", "strength"));
    }

    [Theory]
    [InlineData(null, 50, 28)]
    [InlineData(false, 100, 55)]
    public async Task TransformingIntoABurnedFoeCopiesItsHalvedAttack(
        bool? copies,
        int expected,
        int strengthDamage
    )
    {
        var player = Mon("Player", attack: 100, speed: 200, "ember", "transform");
        var enemy = Mon("Enemy", attack: 100, speed: 1, "splash", "strength");
        enemy.Attributes.MaxHP = enemy.Attributes.HP = 150;
        var rules = new StoredStatRules { TransformCopies = copies };
        RecordingEmitter log = null!;

        var seen = await StoredAtEachTurnEnd(
            player,
            StageStat.Attack,
            player,
            enemy,
            new ScriptedInput("ember", "transform", "strength"),
            rules,
            onLog: l => log = l
        );

        Assert.Equal(StatusCondition.None, player.Battle.Status);
        Assert.Equal(expected, seen[1]);
        Assert.Equal(strengthDamage, FirstHit(log, "Player", "strength"));
    }

    [Theory]
    [InlineData(null, new[] { 25, 6, 1 })]
    [InlineData(false, new[] { 25, 25, 25 })]
    public async Task EachRageBuildQuartersAParalysedHittersSpeedAgain(
        bool? reapplies,
        int[] expected
    )
    {
        var player = Mon("Player", attack: 300, speed: 200, "thunder-wave", "rage");
        var enemy = Mon("Enemy", attack: 100, speed: 100, "pound");
        var rules = new StoredStatRules { ReappliesFoePenalties = reapplies };

        var seen = await StoredAtEachTurnEnd(
            enemy,
            StageStat.Speed,
            player,
            enemy,
            new ScriptedInput("thunder-wave", "rage"),
            rules
        );

        Assert.Equal(expected, seen.Take(3));
    }

    [Theory]
    [InlineData(null, new[] { 50, 25 })]
    [InlineData(false, new[] { 50, 50 })]
    public async Task AnXAttackAgainstABurnedFoeHalvesItsAttackAgain(
        bool? reapplies,
        int[] expected
    )
    {
        var player = Mon("Player", attack: 100, speed: 200, "ember", "strength");
        var enemy = Mon("Enemy", attack: 100, speed: 1, "splash");
        var rules = new StoredStatRules { ReappliesFoePenalties = reapplies };
        var bag = new Bag();
        bag.Add(XAttack.Id);

        var seen = await StoredAtEachTurnEnd(
            enemy,
            StageStat.Attack,
            player,
            enemy,
            new MoveThenItemInput("ember", XAttack, "strength"),
            rules,
            bag: bag
        );

        Assert.Equal(1, player.Battle.Stages.Attack);
        Assert.Equal(expected, seen.Take(2));
    }

    [Theory]
    [InlineData(null, new[] { 50, 25 })]
    [InlineData(false, new[] { 50, 50 })]
    public async Task ADoubleTeamAgainstABurnedFoeHalvesItsAttackAgain(
        bool? reapplies,
        int[] expected
    )
    {
        var player = Mon("Player", attack: 100, speed: 200, "ember", "double-team", "strength");
        var enemy = Mon("Enemy", attack: 100, speed: 1, "splash");
        var rules = new StoredStatRules { ReappliesFoePenalties = reapplies };

        var seen = await StoredAtEachTurnEnd(
            enemy,
            StageStat.Attack,
            player,
            enemy,
            new ScriptedInput("ember", "double-team", "strength"),
            rules
        );

        Assert.Equal(expected, seen.Take(2));
    }

    [Theory]
    [InlineData(false, null, StageStat.Speed, 50)]
    [InlineData(false, StatusCureStoredStats.Recompute, StageStat.Speed, 200)]
    [InlineData(true, null, StageStat.Attack, 100)]
    [InlineData(true, StatusCureStoredStats.Recompute, StageStat.Attack, 200)]
    public async Task AFullRestoreKeepsThePenaltyBelowFullHpAndUnstagesTheStatsAtFullHp(
        bool atFullHp,
        StatusCureStoredStats? cure,
        StageStat watched,
        int expected
    )
    {
        var player = Mon("Player", attack: 100, speed: 200, "swords-dance", "strength");
        if (!atFullHp)
            player.Attributes.HP = 100;
        var enemy = Mon("Enemy", attack: 100, speed: 1, "splash");
        var rules = new StoredStatRules { StatusCure = cure };
        var bag = new Bag();
        bag.Add(FullRestore.Id);

        var seen = await StoredAtEachTurnEnd(
            player,
            watched,
            player,
            enemy,
            new MoveThenItemInput("swords-dance", FullRestore, "strength"),
            rules,
            entry: StatusCondition.Paralysis,
            bag: bag
        );

        Assert.Equal(StatusCondition.None, player.Battle.Status);
        Assert.Equal(expected, seen[1]);
    }

    [Fact]
    public async Task AStatusInflictedAfterAStatChangeAppliesItsPenaltyToTheStoredStat()
    {
        var player = Mon("Player", attack: 100, speed: 200, "splash", "thunder-wave", "strength");
        var enemy = Mon("Enemy", attack: 100, speed: 100, "swords-dance");

        var seen = await StoredAtEachTurnEnd(
            enemy,
            StageStat.Speed,
            player,
            enemy,
            new ScriptedInput("splash", "thunder-wave", "strength"),
            new StoredStatRules()
        );

        Assert.Equal([100, 25], seen.Take(2));
    }

    [Theory]
    [InlineData(null, 50, 28)]
    [InlineData(1, 100, 55)]
    public async Task ABurnedAttackersStoredAttackIsHalvedByTheSeamsDivisor(
        int? burnDivisor,
        int expected,
        int strengthDamage
    )
    {
        var player = Mon("Player", attack: 100, speed: 200, "strength");
        var enemy = Mon("Enemy", attack: 100, speed: 1, "splash");
        var rules = new StoredStatRules { BurnDivisor = burnDivisor };
        RecordingEmitter log = null!;

        var seen = await StoredAtEachTurnEnd(
            player,
            StageStat.Attack,
            player,
            enemy,
            new ScriptedInput("strength"),
            rules,
            entry: StatusCondition.Burn,
            onLog: l => log = l
        );

        Assert.Equal(expected, seen[0]);
        Assert.Equal(strengthDamage, FirstHit(log, "Player", "strength"));
    }

    private static readonly Item XAttack = new()
    {
        Id = 65,
        Name = "x-attack",
        Category = ItemCategory.BattleStatBoost,
        StatBoostStat = StageStat.Attack,
        StatBoostStages = 1,
    };

    private static readonly Item FullRestore = new()
    {
        Id = 16,
        Name = "full-restore",
        Category = ItemCategory.Healing,
        HealsAllHp = true,
        CuresAllStatus = true,
    };

    // The damage of the first hit after the attacker announces the move.
    private static int FirstHit(RecordingEmitter log, string attacker, string move)
    {
        bool used = false;
        foreach (var e in log.Events)
        {
            if (e is MoveUsed m)
                used = m.AttackerName == attacker && m.MoveName == move;
            else if (used && e is DamageDealt d)
                return d.Damage;
        }
        throw new InvalidOperationException($"{attacker} never hit with {move}.");
    }

    private static readonly Item ParalyzeHeal = new()
    {
        Id = 13,
        Name = "paralyze-heal",
        Category = ItemCategory.StatusCure,
        CuredStatus = StatusCondition.Paralysis,
    };

    private Creature Mon(string name, int attack, int speed, params string[] moveNames)
    {
        var creature = TestCreatures.Make(name, hp: 9999, attack: attack, speed: speed);
        if (name == "Enemy")
            creature.Attributes.MaxHP = creature.Attributes.HP = 400;
        foreach (var move in moveNames)
            creature.AddAttack(Move(move));
        return creature;
    }

    private static async Task<List<int>> StoredAtEachTurnEnd(
        Creature watched,
        StageStat stat,
        Creature player,
        Creature enemy,
        IBattleInput playerInput,
        IBattleRules rules,
        StatusCondition? entry = null,
        Bag? bag = null,
        Action<RecordingEmitter>? onLog = null
    )
    {
        var seen = new List<int>();
        var log = await FullBattle.Fight(
            player,
            enemy,
            playerInput,
            new ScriptedInput(enemy.MoveSet[0].Base.Name!),
            rules,
            playerBag: bag,
            playerEntryStatus: entry is { } status ? new CarriedStatus(status, 0) : null,
            onEvent: e =>
            {
                if (e is TurnEnded)
                    seen.Add(StoredStats.Of(watched, stat, rules));
            }
        );
        onLog?.Invoke(log);
        return seen;
    }

    private sealed class MoveThenItemInput(string first, Item item, string then) : IBattleInput
    {
        private int _turn;

        private static PokemonAttack Named(TurnContext c, string name) =>
            c.Attacker.MoveSet.First(m => m.Base.Name == name);

        public Task<PokemonAttack> ChooseMoveAsync(TurnContext context) =>
            Task.FromResult(Named(context, then));

        public Task<TurnChoice> ChooseTurnActionAsync(TurnContext context) =>
            Task.FromResult<TurnChoice>(
                ++_turn switch
                {
                    1 => new MoveTurnChoice(Named(context, first)),
                    2 => new ItemTurnChoice(item),
                    _ => new MoveTurnChoice(Named(context, then)),
                }
            );
    }

    private sealed class StoredStatRules : NoVarianceNoCritHitRules
    {
        public bool? RebuildsOnlyTheChangedStat { get; init; }
        public bool? ReappliesFoePenalties { get; init; }
        public bool? HazeReapplies { get; init; }
        public bool? RestRecomputes { get; init; }
        public StatusCureStoredStats? StatusCure { get; init; }
        public bool? TransformCopies { get; init; }
        public int? BurnDivisor { get; init; }

        public override int StatusPenaltyDivisor(StageStat stat, StatusCondition status) =>
            BurnDivisor is { } divisor && (stat, status) == (StageStat.Attack, StatusCondition.Burn)
                ? divisor
                : base.StatusPenaltyDivisor(stat, status);

        public override int GetSecondaryEffectChance(Attack m, SecondaryEffectKind e) => 100;

        public override bool RollsFullParalysis(IRandomSource rng) => false;

        public override bool StatChangeRebuildsOnlyTheChangedStat =>
            RebuildsOnlyTheChangedStat ?? base.StatChangeRebuildsOnlyTheChangedStat;

        public override bool StatChangeReappliesFoePenalties =>
            ReappliesFoePenalties ?? base.StatChangeReappliesFoePenalties;

        public override bool HazeReappliesPenalties => HazeReapplies ?? base.HazeReappliesPenalties;

        public override bool RestRecomputesStats => RestRecomputes ?? base.RestRecomputesStats;

        public override StatusCureStoredStats StatusCureItemStoredStats(bool alsoHealedHp) =>
            StatusCure ?? base.StatusCureItemStoredStats(alsoHealedHp);

        public override bool TransformCopiesStoredStats =>
            TransformCopies ?? base.TransformCopiesStoredStats;
    }
}
