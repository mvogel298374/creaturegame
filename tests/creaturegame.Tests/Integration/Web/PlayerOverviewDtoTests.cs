using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Tests.TestSupport;
using creaturegame.Web.Battle;

namespace creaturegame.Tests.Integration.Web;

/// <summary>
/// The CHECK POKEMON overview snapshot: <see cref="PlayerOverviewDto.From"/> flattens the live
/// <see cref="Creature"/> into the five Gen 1 stats (with their DV + Stat-Exp) and the moveset. Verifies the
/// stat mapping (actual value / DV / Stat-Exp, single Special) and the move-row category derivation.
/// </summary>
[Collection(MovesCollection.Name)]
public class PlayerOverviewDtoTests(MovesFixture realMoves)
{
    private static int _nextId = 1;

    private static Attack Move(string name, DamageType type, AttackType cls, int power) =>
        new(name, $"{name} description")
        {
            Id = _nextId++,
            DamageType = type,
            AttackType = cls,
            BaseDamage = power,
            Accuracy = 100,
            PowerPointsMax = 15,
        };

    private static Creature BuildCharizard()
    {
        var c = TestCreatures.Make(
            "CHARIZARD",
            level: 50,
            type1: DamageType.Fire,
            type2: DamageType.Flying,
            hp: 153,
            attack: 120,
            defense: 98,
            special: 130,
            speed: 121
        );
        (c.DvHP, c.DvAttack, c.DvDefense, c.DvSpecial, c.DvSpeed) = (15, 9, 12, 15, 8);
        (c.ExpHP, c.ExpAttack, c.ExpDefense, c.ExpSpecial, c.ExpSpeed) = (21440, 8200, 0, 12030, 0);
        return c;
    }

    [Fact]
    public void From_MapsTheFiveGen1Stats_WithActualValueDvAndStatExp()
    {
        var dto = PlayerOverviewDto.From(BuildCharizard(), TestOverview.Context);

        Assert.Equal("CHARIZARD", dto.Name);
        Assert.Equal("CHARIZARD", dto.SpeciesName); // un-nicknamed — Name and SpeciesName still match
        Assert.Equal(50, dto.Level);
        Assert.Equal("Fire", dto.Type1);
        Assert.Equal("Flying", dto.Type2);

        // Exactly the five Gen 1 stats, in order — a single Special, never split.
        Assert.Equal(
            new[] { "HP", "ATK", "DEF", "SPC", "SPD" },
            dto.Stats.Select(s => s.Label).ToArray()
        );

        var hp = dto.Stats[0];
        Assert.Equal((153, 15, 21440), (hp.Value, hp.Dv, hp.StatExp));
        var spc = dto.Stats.Single(s => s.Label == "SPC");
        Assert.Equal((130, 15, 12030), (spc.Value, spc.Dv, spc.StatExp));
    }

    [Fact]
    public void From_LeavesStagesNull_EvenWithStagesInPlay()
    {
        var c = BuildCharizard();
        c.Battle.Stages.RaiseAttack(2);

        Assert.Null(PlayerOverviewDto.From(c, TestOverview.Context).Stages);
    }

    [Fact]
    public void From_ReportsSpeciesNameSeparately_WhenNameIsANickname()
    {
        var c = BuildCharizard();
        c.Name = "Reggie"; // a player nickname — diverges from SpeciesName

        var dto = PlayerOverviewDto.From(c, TestOverview.Context);

        Assert.Equal("Reggie", dto.Name);
        Assert.Equal("CHARIZARD", dto.SpeciesName);
    }

    [Fact]
    public void From_DerivesMoveCategory_ByDamageAndGen1PhysicalSpecialSplit()
    {
        var c = BuildCharizard();
        c.AddAttack(Move("slash", DamageType.Normal, AttackType.Physical, 70)); // damaging, Normal → Physical
        c.AddAttack(Move("flamethrower", DamageType.Fire, AttackType.Special, 95)); // damaging, Fire → Special
        c.AddAttack(Move("growl", DamageType.Normal, AttackType.Physical, 0)); // no power → Status

        var moves = PlayerOverviewDto.From(c, TestOverview.Context).Moves;
        string Category(string n) => moves.Single(m => m.Name == n).Category;

        Assert.Equal("Physical", Category("slash"));
        Assert.Equal("Special", Category("flamethrower"));
        Assert.Equal("Status", Category("growl"));

        var ft = moves.Single(m => m.Name == "flamethrower");
        Assert.Equal(("Fire", 95, 100, 15), (ft.Type, ft.Power, ft.Accuracy, ft.PpMax));
    }

    [Fact]
    public void From_CarriesTheRunsTrainerAndTheTotalExperience()
    {
        var c = BuildCharizard();
        c.Experience = 123_456;

        var dto = PlayerOverviewDto.From(c, TestOverview.Context);

        Assert.Equal(TestOverview.Context.Trainer, dto.Trainer);
        Assert.Equal(123_456, dto.Experience);
    }

    private sealed class SheetReader(Creature player, Action<int> atTurn) : IBattleInput
    {
        private int _turn;

        public Task<PokemonAttack> ChooseMoveAsync(TurnContext context)
        {
            atTurn(++_turn);
            return Task.FromResult(player.MoveSet.First(m => m.PowerPointsCurrent > 0));
        }

        public Task<int> ChooseMimicMoveAsync(MimicChoiceContext context) =>
            Task.FromResult(context.Moves.Count - 1);
    }

    private static Task Fight(Creature player, Creature foe, Action<int> atTurn) =>
        new Battle(
            player,
            foe,
            Gen1TypeChart.Instance,
            new SheetReader(player, atTurn),
            AutoSelectInput.Instance,
            new BattleOptions
            {
                Rules = NoVarianceNoCritHitRules.Instance,
                Rng = new SeededRandomSource(1),
            }
        ).StartFightAsync();

    private static Creature Foe(params Attack[] moves)
    {
        var foe = TestCreatures.Make(
            "VAPOREON",
            type1: DamageType.Water,
            hp: 60,
            attack: 90,
            defense: 80,
            special: 110,
            speed: 1
        );
        foe.SpeciesId = 134;
        foe.BaseSpeed = 65;
        foreach (var move in moves)
            foe.AddAttack(move);
        return foe;
    }

    [Fact]
    public async Task From_ShowsATransformedDittoAsItself_WhileTheBattleUsesTheCopy()
    {
        var ditto = TestCreatures.Make(
            "DITTO",
            type1: DamageType.Normal,
            hp: 500,
            attack: 48,
            defense: 49,
            special: 50,
            speed: 200
        );
        ditto.SpeciesId = 132;
        ditto.BaseSpeed = 48;
        ditto.AddAttack(realMoves.Get("transform"));
        PlayerOverviewDto? before = null,
            sheet = null,
            live = null;

        await Fight(
            ditto,
            Foe(realMoves.Get("tackle")),
            turn =>
            {
                if (turn == 1)
                    before = PlayerOverviewDto.From(ditto, TestOverview.Context);
                if (turn != 2)
                    return;
                sheet = PlayerOverviewDto.From(ditto, TestOverview.Context);
                live = PlayerOverviewDto.FromLive(ditto, TestOverview.Context);
            }
        );

        Assert.Equal((132, "Normal"), (sheet!.SpeciesId, sheet.Type1));
        Assert.Equal(before!.Stats, sheet.Stats);
        Assert.Equal(before.BaseStatTotal, sheet.BaseStatTotal);
        var transform = Assert.Single(sheet.Moves);
        Assert.Equal(("transform", 9), (transform.Name, transform.PpCurrent));
        Assert.True(sheet.Hp < before.Hp);

        Assert.Equal((134, "Water"), (live!.SpeciesId, live.Type1));
        Assert.Equal(90, live.Stats.Single(s => s.Label == "ATK").Value);
        Assert.Equal(before.BaseStatTotal + 17, live.BaseStatTotal);
        Assert.Equal(("tackle", 5), (live.Moves.Single().Name, live.Moves.Single().PpCurrent));
    }

    [Fact]
    public async Task From_ShowsMimicNotTheMoveItCopied_WithTheSlotsOwnPp()
    {
        var player = TestCreatures.Make("MIMICKER", hp: 500, attack: 100, speed: 200);
        player.AddAttack(realMoves.Get("mimic"));
        PlayerOverviewDto? sheet = null,
            live = null;

        await Fight(
            player,
            Foe(realMoves.Get("tackle")),
            turn =>
            {
                if (turn != 2)
                    return;
                sheet = PlayerOverviewDto.From(player, TestOverview.Context);
                live = PlayerOverviewDto.FromLive(player, TestOverview.Context);
            }
        );

        Assert.Equal(("mimic", 9), (sheet!.Moves.Single().Name, sheet.Moves.Single().PpCurrent));
        Assert.Equal("tackle", live!.Moves.Single().Name);
    }

    [Fact]
    public void From_ShowsMimicWithItsOwnPp_WhenTheCopyBroughtItsOwn()
    {
        var c = TestCreatures.Make("MIMICKER");
        c.AddAttack(realMoves.Get("mimic"));
        var slot = c.MoveSet[0];
        slot.PowerPointsCurrent = 7;
        c.RecordMimicSwap(slot, keepsOwnPp: true);
        (slot.Base, slot.PowerPointsCurrent) = (realMoves.Get("tackle"), 5);

        var row = PlayerOverviewDto.From(c, TestOverview.Context).Moves.Single();

        Assert.Equal(("mimic", 7), (row.Name, row.PpCurrent));
    }

    [Fact]
    public async Task From_ShowsTheMimicSlot_WhenTheUserThenTransforms()
    {
        var player = TestCreatures.Make("MEW", hp: 500, speed: 200);
        player.AddAttack(realMoves.Get("mimic"));
        PlayerOverviewDto? sheet = null,
            live = null;

        await Fight(
            player,
            Foe(realMoves.Get("tackle"), realMoves.Get("transform")),
            turn =>
            {
                if (turn != 3)
                    return;
                sheet = PlayerOverviewDto.From(player, TestOverview.Context);
                live = PlayerOverviewDto.FromLive(player, TestOverview.Context);
            }
        );

        Assert.Equal(134, live!.SpeciesId);
        Assert.Equal("mimic", sheet!.Moves.Single().Name);
    }

    [Fact]
    public async Task From_ShowsTheOwnTypesAfterConversion()
    {
        var player = TestCreatures.Make("PORYGON", type1: DamageType.Normal, hp: 500, speed: 200);
        player.AddAttack(realMoves.Get("conversion"));
        player.MoveSet[0].PowerPointsCurrent = 1;
        player.AddAttack(realMoves.Get("tackle"));
        PlayerOverviewDto? sheet = null,
            live = null;

        await Fight(
            player,
            Foe(realMoves.Get("tackle")),
            turn =>
            {
                if (turn != 2)
                    return;
                sheet = PlayerOverviewDto.From(player, TestOverview.Context);
                live = PlayerOverviewDto.FromLive(player, TestOverview.Context);
            }
        );

        Assert.Equal(("Normal", "Water"), (sheet!.Type1, live!.Type1));
    }

    [Fact]
    public void From_PutsEachStatsOwnRankOnItsRow()
    {
        var c = BuildCharizard();
        (c.BaseHP, c.BaseAttack, c.BaseDefense, c.BaseSpecial, c.BaseSpeed) = (200, 1, 200, 1, 200);
        (c.DvHP, c.DvAttack, c.DvDefense, c.DvSpecial, c.DvSpeed) = (0, 15, 0, 15, 0);
        var context = TestOverview.Context with { Species = [TestOverview.Species(1, 60)] };

        var rows = PlayerOverviewDto.From(c, context).Stats.ToDictionary(s => s.Label);

        Assert.Equal((100, 0, 100), (rows["HP"].Rank, rows["ATK"].Rank, rows["DEF"].Rank));
        Assert.Equal((0, 100), (rows["SPC"].Rank, rows["SPD"].Rank));
        Assert.All(["HP", "DEF", "SPD"], stat => Assert.InRange(rows[stat].SpeciesRank, 0, 49));
        Assert.All(["ATK", "SPC"], stat => Assert.InRange(rows[stat].SpeciesRank, 51, 100));
    }
}
