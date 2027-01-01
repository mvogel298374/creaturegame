using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Items;
using creaturegame.Tests.TestSupport;
using static creaturegame.Tests.TestSupport.TestFighters;

namespace creaturegame.Tests.Integration.Flow;

/// <summary>A trainer using items in a full battle (GENERATION_SEAMS.md §2, Trainer items).</summary>
public class TrainerItemTests
{
    private const int Faster = 200;
    private const int Slower = 50;

    private static readonly (TrainerItem, Item) FullHeal = (
        new(27, 1, new TrainerItemTrigger.Statused()),
        new Item
        {
            Id = 27,
            Name = "full-heal",
            Category = ItemCategory.StatusCure,
            CuresAllStatus = true,
        }
    );

    private static readonly (TrainerItem, Item) Potion = (
        new(17, 1, new TrainerItemTrigger.HpBelow(4), ChancePercent: 50),
        new Item
        {
            Id = 17,
            Name = "potion",
            Category = ItemCategory.Healing,
            HealAmount = 20,
        }
    );

    private static Creature Foe(int hp = 100, int maxHp = 100)
    {
        var foe = Fighter("Foe", hp: maxHp, attack: 5, speed: 100, defense: 200);
        foe.Attributes.HP = hp;
        return foe;
    }

    private static Task<RecordingEmitter> FightAsync(
        Creature foe,
        int playerSpeed,
        (TrainerItem, Item)[] items,
        Action<int>? onTurn = null,
        IBattleRules? rules = null,
        IRandomSource? rng = null,
        ScriptedInput? foeInput = null,
        int playerAttack = 5
    ) =>
        FullBattle.Fight(
            Fighter("Player", hp: 900, attack: playerAttack, speed: playerSpeed, defense: 200),
            foe,
            new ScriptedInput("tackle"),
            foeInput ?? new ScriptedInput("tackle"),
            rules,
            rng ?? new LowestRollSource(),
            onEvent: e =>
            {
                if (e is TurnStarted t)
                    onTurn?.Invoke(t.TurnNumber);
            },
            foeItems: new TrainerItemStock("Misty", items)
        );

    private static bool FoeMoved(RecordingEmitter log, int turn) =>
        log.InTurn(turn).OfType<MoveUsed>().Any(m => m.AttackerName == "Foe");

    [Fact]
    public async Task AnItem_ReplacesTheMove_AfterAFasterPlayersMove_AndIsUsedOnce()
    {
        var log = await FightAsync(Foe(hp: 20), Faster, [Potion]);

        var turn = log.InTurn(1).Where(e => e is MoveUsed or ItemUsed or Healed).ToList();
        Assert.Collection(
            turn,
            e => Assert.Equal("Player", Assert.IsType<MoveUsed>(e).AttackerName),
            e => Assert.Equal(("potion", "Misty"), Named(Assert.IsType<ItemUsed>(e))),
            e => Assert.Equal(20, Assert.IsType<Healed>(e).HealAmount)
        );
        Assert.True(FoeMoved(log, 2));
        Assert.Single(log.Of<ItemUsed>());
    }

    private static (string, string?) Named(ItemUsed used) => (used.ItemName, used.TrainerName);

    // pokered AICheckIfHPBelowFraction divides max HP in whole numbers, then compares strictly.
    [Theory]
    [InlineData(25, 100, false)]
    [InlineData(24, 100, true)]
    [InlineData(14, 59, false)]
    [InlineData(13, 59, true)]
    public async Task APotion_NeedsHpStrictlyBelowAQuarter(int hp, int maxHp, bool used)
    {
        var log = await FightAsync(Foe(hp, maxHp), Slower, [Potion]);

        Assert.Equal(used, log.InTurn(1).OfType<ItemUsed>().Any());
        Assert.Equal(!used, FoeMoved(log, 1));
    }

    [Fact]
    public async Task APotionsChance_IsRolledEachTurnItIsDue_AndNeverForAFullHeal()
    {
        var foe = Foe();
        var rng = new RecordingRandomSource(new HighestRollSource());

        var log = await FightAsync(
            foe,
            Slower,
            [FullHeal, Potion],
            turn =>
            {
                if (turn == 2)
                    foe.Battle.Status = StatusCondition.Burn;
                if (turn == 3)
                {
                    Assert.DoesNotContain("Next(100)", rng.Draws);
                    foe.Attributes.HP = 20;
                }
                if (turn == 5)
                    Assert.Equal(2, rng.Draws.Count(d => d == "Next(100)"));
            },
            rng: rng
        );

        Assert.Equal("full-heal", Assert.Single(log.Of<ItemUsed>()).ItemName);
        Assert.Equal(2, log.TurnOf(e => e is ItemUsed));
    }

    [Fact]
    public async Task BothItems_WorkWhileAsleep_TheFullHealFirst_AndNeitherTwice()
    {
        var foe = Foe();

        var log = await FightAsync(
            foe,
            Slower,
            [FullHeal, Potion],
            turn =>
            {
                if (turn > 3)
                    return;
                foe.Attributes.HP = 20;
                foe.Battle.Status = StatusCondition.Sleep;
                foe.Battle.SleepTurns = 7;
            }
        );

        Assert.Equal("full-heal", log.InTurn(1).OfType<ItemUsed>().Single().ItemName);
        Assert.Equal("potion", log.InTurn(2).OfType<ItemUsed>().Single().ItemName);
        Assert.Contains(log.InTurn(3), e => e is ActionBlocked);
        Assert.Equal(2, log.Of<ItemUsed>().Count());
    }

    [Fact]
    public async Task APoisonTick_StillFollowsAnItem()
    {
        var foe = Foe(hp: 20);

        var log = await FightAsync(
            foe,
            Slower,
            [Potion],
            turn =>
            {
                if (turn == 1)
                    foe.Battle.Status = StatusCondition.Poison;
            }
        );

        var turn = log.InTurn(1).ToList();
        Assert.InRange(
            turn.FindIndex(e => e is ItemUsed),
            0,
            turn.FindIndex(e => e is StatusDamage)
        );
    }

    // pokered AICureStatus leaves wEnemyMonSpeed as paralysis cut it.
    [Theory]
    [InlineData(null, 25)]
    [InlineData(StatusCureStoredStats.Recompute, 100)]
    public async Task ATrainersFullHeal_KeepsParalysissSpeedCut_UnlessTheRulesRestoreIt(
        StatusCureStoredStats? cure,
        int speed
    )
    {
        var foe = Foe();
        var rules = new TrainerRules { Cure = cure };
        int after = 0;

        await FightAsync(
            foe,
            Faster,
            [FullHeal],
            turn =>
            {
                if (turn == 1)
                    foe.Battle.Status = StatusCondition.Paralysis;
                if (turn == 2)
                {
                    Assert.Equal(StatusCondition.None, foe.Battle.Status);
                    after = StatusResolver.EffectiveSpeed(foe, rules);
                }
            },
            rules
        );

        Assert.Equal(speed, after);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task ATrainersFullHeal_AsksTheTrainersRuleAboutConfusion_NotThePlayers(
        bool trainersCures,
        bool playersCures
    )
    {
        var foe = Foe();

        var log = await FightAsync(
            foe,
            Slower,
            [FullHeal],
            turn =>
            {
                if (turn != 1)
                    return;
                foe.Battle.Status = StatusCondition.Burn;
                foe.Battle.ConfusedTurns = 5;
            },
            new TrainerRules
            {
                TrainersCureConfusion = trainersCures,
                PlayersCureConfusion = playersCures,
            }
        );

        Assert.Contains(log.InTurn(1), e => e is StatusCleared);
        Assert.Equal(trainersCures, log.InTurn(1).Any(e => e is ConfusionCleared));
    }

    // pokered AICureStatus resets BADLY_POISONED, so a later burn ticks at 1/16 again.
    [Theory]
    [InlineData(true, 6)]
    [InlineData(false, 24)]
    public async Task ATrainersFullHeal_EndsToxicsGrowingDamage_UnlessTheRulesKeepIt(
        bool clears,
        int laterBurn
    )
    {
        var foe = Foe();

        var log = await FightAsync(
            foe,
            Slower,
            [FullHeal],
            turn =>
            {
                if (turn == 1)
                {
                    foe.Battle.Status = StatusCondition.BadPoison;
                    foe.Battle.ToxicCounter = 4;
                }
                if (turn == 2)
                    foe.Battle.Status = StatusCondition.Burn;
            },
            new TrainerRules { ToxicCleared = clears }
        );

        Assert.Equal(1, log.TurnOf(e => e is ItemUsed));
        Assert.Equal(laterBurn, log.InTurn(2).OfType<StatusDamage>().First().Damage);
    }

    [Theory]
    [InlineData(TrainerItemTiming.InOwnSlot, 2, 3)]
    [InlineData(TrainerItemTiming.BeforeAnyMove, 3, 2)]
    public async Task AChargingMove_WaitsOutAnItemInTheOwnSlot_ButHoldsBackAnEarlierOne(
        TrainerItemTiming timing,
        int itemTurn,
        int strikeTurn
    )
    {
        var foe = Foe();
        foe.AddAttack(
            new Attack
            {
                Id = 13,
                Name = "razor-wind",
                BaseDamage = 80,
                Accuracy = 100,
                AttackType = AttackType.Physical,
                PowerPointsMax = 10,
                Effect = MoveEffect.TwoTurn,
            }
        );

        var log = await FightAsync(
            foe,
            Slower,
            [FullHeal],
            turn =>
            {
                if (turn == 2)
                    foe.Battle.Status = StatusCondition.Burn;
            },
            new TrainerRules { Timing = timing },
            foeInput: new ScriptedInput("razor-wind", "tackle")
        );

        Assert.Equal(1, log.TurnOf(e => e is ChargingUp));
        Assert.Equal(itemTurn, log.TurnOf(e => e is ItemUsed));
        Assert.Equal(strikeTurn, log.TurnOf(e => e is DamageDealt { TargetName: "Player" }));
    }

    [Fact]
    public async Task ARechargeTurn_HoldsBackAnItemBeforeAnyMove()
    {
        var foe = Foe();

        var log = await FightAsync(
            foe,
            Slower,
            [FullHeal],
            turn =>
            {
                if (turn != 1)
                    return;
                foe.Battle.Status = StatusCondition.Burn;
                foe.Battle.IsRecharging = true;
            },
            new TrainerRules { Timing = TrainerItemTiming.BeforeAnyMove }
        );

        Assert.Contains(log.InTurn(1), e => e is Recharging);
        Assert.Equal(2, log.TurnOf(e => e is ItemUsed));
    }

    [Fact]
    public async Task ATrap_DoesNotCountDown_WhileItsUserSpendsTheTurnOnAnItem()
    {
        var foe = Foe();
        foe.AddAttack(
            new Attack
            {
                Id = 35,
                Name = "wrap",
                BaseDamage = 15,
                Accuracy = 100,
                AttackType = AttackType.Physical,
                PowerPointsMax = 99,
                Effect = MoveEffect.Binding,
            }
        );
        Task<RecordingEmitter> Wrapped(Creature binder, (TrainerItem, Item)[] items) =>
            FightAsync(
                binder,
                Slower,
                items,
                turn =>
                {
                    if (turn == 2)
                        binder.Battle.Status = StatusCondition.Burn;
                },
                new TrainerRules(),
                foeInput: new ScriptedInput("wrap", "tackle")
            );

        var without = await Wrapped(foe, []);
        foe.Attributes.HP = foe.Attributes.MaxHP;
        var with = await Wrapped(foe, [FullHeal]);

        Assert.Equal(2, with.TurnOf(e => e is ItemUsed));
        int FirstPlayerMove(RecordingEmitter log) =>
            log.TurnOf(e => e is MoveUsed { AttackerName: "Player" });
        Assert.Equal(FirstPlayerMove(without) + 1, FirstPlayerMove(with));
    }

    [Fact]
    public async Task AnItemBeforeAnyMove_ComesBeforeAFasterPlayersMove()
    {
        var log = await FightAsync(
            Foe(hp: 20),
            Faster,
            [Potion],
            rules: new TrainerRules { Timing = TrainerItemTiming.BeforeAnyMove }
        );

        var turn = log.InTurn(1).ToList();
        Assert.InRange(turn.FindIndex(e => e is ItemUsed), 0, turn.FindIndex(e => e is MoveUsed));
        Assert.False(FoeMoved(log, 1));
    }

    [Fact]
    public async Task AFaintedPokemon_GetsNoItem()
    {
        var log = await FightAsync(Foe(hp: 20), Faster, [Potion], playerAttack: 999);

        Assert.Empty(log.Of<ItemUsed>());
    }

    private sealed class TrainerRules() : DelegatingBattleRules(new LowestRollSource())
    {
        public override int RollBindingTurns() => 3;

        public StatusCureStoredStats? Cure { get; init; }
        public TrainerItemTiming? Timing { get; init; }
        public bool TrainersCureConfusion { get; init; }
        public bool PlayersCureConfusion { get; init; }
        public bool ToxicCleared { get; init; } = true;

        public override bool TrainerCureAllItemCuresConfusion => TrainersCureConfusion;

        public override bool CureAllItemCuresConfusion => PlayersCureConfusion;

        public override bool StatusCureItemClearsBadPoison(bool alsoHealedHp) => ToxicCleared;

        public override StatusCureStoredStats TrainerCureStoredStats =>
            Cure ?? base.TrainerCureStoredStats;

        public override TrainerItemTiming TrainerItemTiming => Timing ?? base.TrainerItemTiming;
    }
}
