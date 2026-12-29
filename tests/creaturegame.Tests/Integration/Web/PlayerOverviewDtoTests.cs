using creaturegame.Attacks;
using creaturegame.Creatures;
using creaturegame.Tests.TestSupport;
using creaturegame.Web.Battle;

namespace creaturegame.Tests.Integration.Web;

/// <summary>
/// The CHECK POKEMON overview snapshot: <see cref="PlayerOverviewDto.From"/> flattens the live
/// <see cref="Creature"/> into the five Gen 1 stats (with their DV + Stat-Exp) and the moveset. Verifies the
/// stat mapping (actual value / DV / Stat-Exp, single Special) and the move-row category derivation.
/// </summary>
public class PlayerOverviewDtoTests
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
