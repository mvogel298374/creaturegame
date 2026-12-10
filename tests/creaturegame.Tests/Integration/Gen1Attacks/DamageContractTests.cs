using creaturegame.Combat;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Integration.Gen1Attacks;

/// <summary>
/// The baseline contract every standard damaging move shares: it deals damage on hit, spends one
/// PP, and can miss when its accuracy roll fails. Moves with their own damage formula (OHKO,
/// two-turn) are covered by their dedicated capability classes instead.
/// </summary>
[Collection(MovesCollection.Name)]
public class DamageContractTests(MovesFixture moves) : Gen1MoveContract(moves)
{
    [Theory]
    [InlineData("pound")]
    [InlineData("karate-chop")]
    [InlineData("double-slap")]
    [InlineData("comet-punch")]
    [InlineData("mega-punch")]
    [InlineData("pay-day")]
    [InlineData("fire-punch")]
    [InlineData("ice-punch")]
    [InlineData("thunder-punch")]
    [InlineData("scratch")]
    [InlineData("vice-grip")]
    [InlineData("cut")]
    [InlineData("gust")]
    [InlineData("wing-attack")]
    [InlineData("bind")]
    [InlineData("slam")]
    [InlineData("vine-whip")]
    [InlineData("stomp")]
    [InlineData("double-kick")]
    [InlineData("mega-kick")]
    [InlineData("jump-kick")]
    [InlineData("rolling-kick")]
    [InlineData("headbutt")]
    [InlineData("horn-attack")]
    [InlineData("fury-attack")]
    [InlineData("tackle")]
    [InlineData("body-slam")]
    [InlineData("wrap")]
    [InlineData("take-down")]
    [InlineData("thrash")]
    [InlineData("double-edge")]
    [InlineData("poison-sting")]
    [InlineData("pin-missile")]
    [InlineData("bite")]
    [InlineData("twineedle")]
    [InlineData("acid")]
    [InlineData("ember")]
    [InlineData("flamethrower")]
    [InlineData("water-gun")]
    [InlineData("hydro-pump")]
    [InlineData("surf")]
    [InlineData("ice-beam")]
    [InlineData("blizzard")]
    [InlineData("psybeam")]
    [InlineData("bubble-beam")]
    [InlineData("aurora-beam")]
    [InlineData("hyper-beam")]
    [InlineData("peck")]
    [InlineData("drill-peck")]
    [InlineData("submission")]
    [InlineData("low-kick")]
    [InlineData("strength")]
    [InlineData("rock-throw")]
    [InlineData("earthquake")]
    [InlineData("fire-spin")]
    [InlineData("confusion")]
    [InlineData("psychic")]
    [InlineData("quick-attack")]
    [InlineData("rage")]
    [InlineData("egg-bomb")]
    [InlineData("smog")]
    [InlineData("sludge")]
    [InlineData("bone-club")]
    [InlineData("fire-blast")]
    [InlineData("waterfall")]
    [InlineData("clamp")]
    [InlineData("swift")]
    [InlineData("spike-cannon")]
    [InlineData("barrage")]
    [InlineData("constrict")]
    [InlineData("bubble")]
    [InlineData("dizzy-punch")]
    [InlineData("crabhammer")]
    [InlineData("hyper-fang")]
    [InlineData("rock-slide")]
    [InlineData("slash")]
    [InlineData("tri-attack")]
    public async Task DealsDamageOnHit(string moveName)
    {
        var result = await new MoveScenario()
            .Defender(TestCreatures.Make("Defender", hp: 500, defense: 80, special: 80))
            .Use(Move(moveName));

        Assert.True(result.Has<DamageDealt>(), "expected a DamageDealt event");
        Assert.True(result.TotalDamage > 0, "expected non-zero damage");
        Assert.True(result.Defender.Attributes.HP < result.Defender.Attributes.MaxHP);
    }

    [Theory]
    [InlineData("pound")]
    [InlineData("karate-chop")]
    [InlineData("double-slap")]
    [InlineData("comet-punch")]
    [InlineData("mega-punch")]
    [InlineData("pay-day")]
    [InlineData("fire-punch")]
    [InlineData("ice-punch")]
    [InlineData("thunder-punch")]
    [InlineData("scratch")]
    [InlineData("vice-grip")]
    [InlineData("cut")]
    [InlineData("gust")]
    [InlineData("wing-attack")]
    [InlineData("bind")]
    [InlineData("slam")]
    [InlineData("vine-whip")]
    [InlineData("stomp")]
    [InlineData("double-kick")]
    [InlineData("mega-kick")]
    [InlineData("jump-kick")]
    [InlineData("rolling-kick")]
    [InlineData("headbutt")]
    [InlineData("horn-attack")]
    [InlineData("fury-attack")]
    [InlineData("tackle")]
    [InlineData("body-slam")]
    [InlineData("wrap")]
    [InlineData("take-down")]
    [InlineData("thrash")]
    [InlineData("double-edge")]
    [InlineData("poison-sting")]
    [InlineData("pin-missile")]
    [InlineData("bite")]
    [InlineData("twineedle")]
    [InlineData("acid")]
    [InlineData("ember")]
    [InlineData("flamethrower")]
    [InlineData("water-gun")]
    [InlineData("hydro-pump")]
    [InlineData("surf")]
    [InlineData("ice-beam")]
    [InlineData("blizzard")]
    [InlineData("psybeam")]
    [InlineData("bubble-beam")]
    [InlineData("aurora-beam")]
    [InlineData("hyper-beam")]
    [InlineData("peck")]
    [InlineData("drill-peck")]
    [InlineData("submission")]
    [InlineData("low-kick")]
    [InlineData("strength")]
    [InlineData("rock-throw")]
    [InlineData("earthquake")]
    [InlineData("fire-spin")]
    [InlineData("confusion")]
    [InlineData("psychic")]
    [InlineData("quick-attack")]
    [InlineData("rage")]
    [InlineData("egg-bomb")]
    [InlineData("smog")]
    [InlineData("sludge")]
    [InlineData("bone-club")]
    [InlineData("fire-blast")]
    [InlineData("waterfall")]
    [InlineData("clamp")]
    [InlineData("swift")]
    [InlineData("spike-cannon")]
    [InlineData("barrage")]
    [InlineData("constrict")]
    [InlineData("bubble")]
    [InlineData("dizzy-punch")]
    [InlineData("crabhammer")]
    [InlineData("hyper-fang")]
    [InlineData("rock-slide")]
    [InlineData("slash")]
    [InlineData("tri-attack")]
    public async Task DecrementsPpByOneOnUse(string moveName)
    {
        var move = Move(moveName);
        var result = await new MoveScenario()
            .Defender(TestCreatures.Make("Defender", hp: 9999, defense: 250))
            .Use(move);

        Assert.Equal(move.PowerPointsMax - 1, result.Move.PowerPointsCurrent);
    }

    // Only the sub-100%-accuracy single-action damaging moves can actually miss.
    // (jump-kick also misses but takes crash damage — covered by CrashDamageContractTests.)
    [Theory]
    [InlineData("double-slap")]
    [InlineData("comet-punch")]
    [InlineData("mega-punch")]
    [InlineData("cut")]
    [InlineData("bind")]
    [InlineData("slam")]
    [InlineData("mega-kick")]
    [InlineData("rolling-kick")]
    [InlineData("fury-attack")]
    [InlineData("wrap")]
    [InlineData("take-down")]
    [InlineData("pin-missile")]
    [InlineData("hydro-pump")]
    [InlineData("blizzard")]
    [InlineData("hyper-beam")]
    [InlineData("submission")]
    [InlineData("low-kick")]
    [InlineData("rock-throw")]
    [InlineData("fire-spin")]
    [InlineData("egg-bomb")]
    [InlineData("smog")]
    [InlineData("bone-club")]
    [InlineData("fire-blast")]
    [InlineData("clamp")]
    [InlineData("barrage")]
    public async Task MissesWhenAccuracyRollFails(string moveName)
    {
        var result = await new MoveScenario().Rules(NeverHitRules.Instance).Use(Move(moveName));

        Assert.True(result.Has<MoveMissed>());
        Assert.False(result.Has<DamageDealt>());
        Assert.Equal(result.Defender.Attributes.MaxHP, result.Defender.Attributes.HP);
    }

    // The faster foe Tackles every turn until the player's Tackle fells it.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AGen1OpponentSpendsNoPp(bool alt)
    {
        var player = TestCreatures.Make("Player", hp: 9999, speed: 1);
        player.AddAttack(Move("tackle"));
        var enemy = TestCreatures.Make("Enemy", hp: 150, speed: 200);
        enemy.AddAttack(Move("tackle"));
        int max = enemy.MoveSet[0].Base.PowerPointsMax;

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("tackle"),
            new ScriptedInput("tackle"),
            alt
                ? TestAltProfile.Instance.BuildBattleRules(new SeededRandomSource(0))
                : new ScriptableRules().Deterministic()
        );

        int foeUses = log.Of<MoveUsed>().Count(m => m.AttackerName == "Enemy");
        int playerUses = log.Of<MoveUsed>().Count(m => m.AttackerName == "Player");
        Assert.True(foeUses > 1, "the foe tackles more than once");
        Assert.Equal(alt ? max - foeUses : max, enemy.MoveSet[0].PowerPointsCurrent);
        Assert.Equal(max - playerUses, player.MoveSet[0].PowerPointsCurrent);
    }
}
