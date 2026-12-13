using creaturegame.Combat;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Integration.Gen1Attacks;

/// <summary>
/// Binding moves (Bind, Wrap, Clamp, Fire Spin, …) deal damage and trap the target for 2–5 turns. Gen 1 deals
/// NO end-of-turn residual chip — the per-turn damage is the binder re-using the move (the binder is locked in;
/// see <c>BindingMechanic</c> / <c>BindingInteractionTests</c>). This contract pins that a single use deals
/// damage, starts the trap, and sets the victim's turn counter.
/// </summary>
[Collection(MovesCollection.Name)]
public class BindingContractTests(MovesFixture moves) : Gen1MoveContract(moves)
{
    [Theory]
    [InlineData("bind")]
    [InlineData("wrap")]
    [InlineData("fire-spin")]
    [InlineData("clamp")]
    public async Task DealsDamageAndStartsBinding(string moveName)
    {
        var result = await new MoveScenario()
            .Defender(TestCreatures.Make("D", hp: 9999, defense: 80))
            .Use(Move(moveName));

        Assert.True(result.Has<DamageDealt>());
        Assert.True(result.TotalDamage > 0);

        var binding = result.First<BindingStarted>();
        Assert.NotNull(binding);
        Assert.Equal(result.Defender.Name, binding!.TargetName);
        Assert.InRange(result.Defender.Battle.BindingTurnsRemaining, 2, 5);
    }

    [Theory]
    [InlineData(false, TrapStartLine.Silent)]
    [InlineData(true, TrapStartLine.Squeezed)]
    public async Task TheRulesPickTheTrapStartLine(bool alt, TrapStartLine expected)
    {
        var player = TestCreatures.Make("Player", hp: 500, attack: 200, speed: 200);
        player.AddAttack(Move("wrap"));
        var enemy = TestCreatures.Make("Enemy", hp: 300, speed: 1);
        enemy.AddAttack(Move("splash"));

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("wrap"),
            new ScriptedInput("splash"),
            new TrapLineRules(alt)
        );

        Assert.NotEmpty(log.Of<BindingStarted>());
        Assert.All(log.Of<BindingStarted>(), b => Assert.Equal(expected, b.Line));
        Assert.False(enemy.IsAlive());
    }

    // pokered .MultiturnMoveCheck repeats the binder's move (core.asm:3554-3566).
    [Theory]
    [InlineData(false, "wrap continues")]
    [InlineData(true, "tackle")]
    public async Task TheRulesDecideWhetherTheBinderIsLockedIn(bool alt, string secondTurn)
    {
        var player = TestCreatures.Make("Player", hp: 500, attack: 200, speed: 200);
        player.AddAttack(Move("wrap"));
        player.AddAttack(Move("tackle"));
        var enemy = TestCreatures.Make("Enemy", hp: 300, speed: 1);
        enemy.AddAttack(Move("splash"));

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("wrap", "tackle"),
            new ScriptedInput("splash"),
            new BindingLockRules(alt)
        );

        var playerTurns = log
            .Events.Select(e =>
                e switch
                {
                    MoveUsed { AttackerName: "Player" } m => m.MoveName,
                    BindingContinues { CreatureName: "Player" } b => $"{b.MoveName} continues",
                    _ => null,
                }
            )
            .OfType<string>()
            .ToList();
        Assert.Equal(["wrap", secondTurn], playerTurns.Take(2));
    }

    private sealed class BindingLockRules(bool alt) : NoVarianceNoCritHitRules
    {
        public override bool BindingLocksUser =>
            alt
                ? TestAltProfile
                    .Instance.BuildBattleRules(new SeededRandomSource(0))
                    .BindingLocksUser
                : base.BindingLocksUser;
    }

    private sealed class TrapLineRules(bool alt) : NoVarianceNoCritHitRules
    {
        public override TrapStartLine TrapStartLine =>
            alt
                ? TestAltProfile.Instance.BuildBattleRules(new SeededRandomSource(0)).TrapStartLine
                : base.TrapStartLine;
    }
}
