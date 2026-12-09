using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Integration.Gen1Attacks;

/// <summary>
/// Moves with a chance-based secondary status (the elemental punches) apply it on hit, never on a
/// miss, and never overwrite an existing major status (Gen 1 single-status rule).
/// </summary>
[Collection(MovesCollection.Name)]
public class SecondaryStatusContractTests(MovesFixture moves) : Gen1MoveContract(moves)
{
    [Theory]
    [InlineData("fire-punch", StatusCondition.Burn)]
    [InlineData("ice-punch", StatusCondition.Freeze)]
    [InlineData("thunder-punch", StatusCondition.Paralysis)]
    [InlineData("poison-sting", StatusCondition.Poison)]
    [InlineData("twineedle", StatusCondition.Poison)] // 2 hits + 20% poison
    [InlineData("ember", StatusCondition.Burn)]
    [InlineData("flamethrower", StatusCondition.Burn)]
    [InlineData("ice-beam", StatusCondition.Freeze)]
    [InlineData("blizzard", StatusCondition.Freeze)]
    [InlineData("thunder-shock", StatusCondition.Paralysis)]
    [InlineData("thunderbolt", StatusCondition.Paralysis)]
    [InlineData("thunder", StatusCondition.Paralysis)]
    [InlineData("smog", StatusCondition.Poison)]
    [InlineData("sludge", StatusCondition.Poison)]
    [InlineData("fire-blast", StatusCondition.Burn)]
    public async Task AppliesSecondaryStatusOnHit(string moveName, StatusCondition expected)
    {
        var result = await new MoveScenario()
            .Rules(ForceSecondaryRules.Instance)
            .Defender(TestCreatures.Make("Defender", hp: 500))
            .Use(Move(moveName));

        Assert.Equal(expected, result.Defender.Battle.Status);
        Assert.Contains(result.Events, e => e is StatusApplied);
    }

    [Theory]
    [InlineData("fire-punch")]
    [InlineData("ice-punch")]
    [InlineData("thunder-punch")]
    [InlineData("poison-sting")]
    [InlineData("twineedle")]
    [InlineData("ember")]
    [InlineData("flamethrower")]
    [InlineData("ice-beam")]
    [InlineData("blizzard")]
    [InlineData("thunder-shock")]
    [InlineData("thunderbolt")]
    [InlineData("thunder")]
    [InlineData("smog")]
    [InlineData("sludge")]
    [InlineData("fire-blast")]
    public async Task NoSecondaryStatusOnMiss(string moveName)
    {
        var result = await new MoveScenario().Rules(NeverHitRules.Instance).Use(Move(moveName));

        Assert.Equal(StatusCondition.None, result.Defender.Battle.Status);
    }

    [Theory]
    [InlineData("fire-punch")]
    [InlineData("ice-punch")]
    [InlineData("thunder-punch")]
    [InlineData("poison-sting")]
    [InlineData("twineedle")]
    [InlineData("ember")]
    [InlineData("flamethrower")]
    [InlineData("ice-beam")]
    [InlineData("blizzard")]
    [InlineData("thunder-shock")]
    [InlineData("thunderbolt")]
    [InlineData("thunder")]
    [InlineData("smog")]
    [InlineData("sludge")]
    [InlineData("fire-blast")]
    public async Task NoSecondaryStatusWhenTargetAlreadyStatused(string moveName)
    {
        var defender = TestCreatures.Make("Defender", hp: 500);
        defender.Battle.Status = StatusCondition.Poison;

        var result = await new MoveScenario()
            .Rules(ForceSecondaryRules.Instance)
            .Defender(defender)
            .Use(Move(moveName));

        Assert.Equal(StatusCondition.Poison, result.Defender.Battle.Status); // not overwritten
    }

    private static readonly IBattleRules Alt = TestAltProfile.Instance.BuildBattleRules(
        new SeededRandomSource(0)
    );

    // The foe takes its status as the player's move is announced; every secondary lands.
    private async Task<IReadOnlyList<BattleEvent>> FirstTurnAgainst(
        StatusCondition held,
        string move,
        ScriptableRules rules
    )
    {
        var player = TestCreatures.Make("Player", hp: 500, speed: 200);
        player.AddAttack(Move(move));
        var enemy = TestCreatures.Make(
            "Enemy",
            type1: DamageType.Water,
            hp: 5000,
            attack: 300,
            speed: 1
        );
        enemy.AddAttack(Move("tackle"));
        bool set = false;

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput(move),
            new ScriptedInput("tackle"),
            rules.Deterministic().ForceSecondary(),
            onEvent: e =>
            {
                if (set || e is not MoveUsed { AttackerName: "Player" })
                    return;
                set = true;
                enemy.Battle.Status = held;
            }
        );
        return log.InTurn(1);
    }

    [Theory]
    [InlineData("thunder-wave")]
    [InlineData("thunder-shock")]
    public async Task AStatusedTargetTakesNoSecondStatus(string move)
    {
        var turn = await FirstTurnAgainst(StatusCondition.Poison, move, new ScriptableRules());

        Assert.DoesNotContain(turn, e => e is StatusApplied);
    }

    [Fact]
    public async Task AThawingHitDoesNotAlsoBurn()
    {
        var turn = await FirstTurnAgainst(StatusCondition.Freeze, "ember", new ScriptableRules());

        Assert.Contains(
            turn,
            e => e is StatusCleared { CreatureName: "Enemy", WasStatus: StatusCondition.Freeze }
        );
        Assert.DoesNotContain(turn, e => e is StatusApplied);
    }

    [Theory]
    [InlineData(StatusCondition.Poison, "thunder-wave", StatusCondition.Paralysis)]
    [InlineData(StatusCondition.Poison, "thunder-shock", StatusCondition.Paralysis)]
    public async Task AnAltProfileNewStatusReplacesTheCurrentOne(
        StatusCondition held,
        string move,
        StatusCondition applied
    )
    {
        var turn = await FirstTurnAgainst(
            held,
            move,
            new ScriptableRules().StatusBlocksNewStatus(Alt.StatusedTargetBlocksNewStatus)
        );

        Assert.Contains(
            turn,
            e => e is StatusApplied { TargetName: "Enemy" } a && a.Status == applied
        );
    }

    [Fact]
    public async Task AnAltProfileThawingHitAlsoRollsItsBurn()
    {
        var turn = await FirstTurnAgainst(
            StatusCondition.Freeze,
            "ember",
            new ScriptableRules().ThawEndsSideEffect(Alt.ThawEndsTheHitsSideEffect)
        );

        Assert.Contains(
            turn,
            e => e is StatusCleared { CreatureName: "Enemy", WasStatus: StatusCondition.Freeze }
        );
        Assert.Contains(turn, e => e is StatusApplied { Status: StatusCondition.Burn });
    }

    // The Normal-type case: ImmunityContractTests.
    [Fact]
    public async Task BodySlamParalyzesANonNormalTarget()
    {
        var result = await new MoveScenario()
            .Rules(ForceSecondaryRules.Instance)
            .Defender(TestCreatures.Make("Defender", type1: DamageType.Water, hp: 500))
            .Use(Move("body-slam"));

        Assert.Equal(StatusCondition.Paralysis, result.Defender.Battle.Status);
        Assert.Contains(result.Events, e => e is StatusApplied);
    }

    // Lick is Ghost-type (0× vs Normal and — the Gen 1 bug — vs Psychic; see ImmunityContractTests).
    // Against a non-immune target it deals damage, spends a PP, and lands its 30% paralysis secondary.
    [Fact]
    public async Task LickDamagesAndParalyzesANonImmuneTarget()
    {
        var move = Move("lick");
        var result = await new MoveScenario()
            .Rules(ForceSecondaryRules.Instance)
            .Defender(TestCreatures.Make("Defender", type1: DamageType.Water, hp: 500))
            .Use(move);

        Assert.True(result.Has<DamageDealt>());
        Assert.True(result.TotalDamage > 0);
        Assert.Equal(StatusCondition.Paralysis, result.Defender.Battle.Status);
        Assert.Equal(move.PowerPointsMax - 1, result.Move.PowerPointsCurrent);
    }
}
