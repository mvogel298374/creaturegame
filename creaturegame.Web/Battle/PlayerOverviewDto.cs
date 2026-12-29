using creaturegame.Attacks;
using creaturegame.Creatures;
using creaturegame.DB;
using creaturegame.Generations;

namespace creaturegame.Web.Battle;

/// <summary>What a sheet needs from the run besides the creature: its trainer and the species it is ranked among.</summary>
public sealed record OverviewContext(RunTrainer Trainer, IReadOnlyList<PokemonSpecies> Species);

/// <summary>
/// On-demand snapshot of the live player creature for the in-battle "CHECK POKEMON" status screen. Read from the in-session <see cref="Creature"/> by <c>GameController</c> and rendered client-side.
/// Reflects the Gen 1 model — five stats with a single <c>Special</c>, physical/special by move type — and
/// reports the <b>permanent</b> stats (<see cref="Attributes"/>), not in-battle stage-adjusted values.
/// </summary>
public sealed record PlayerOverviewDto(
    string Name,
    string SpeciesName,
    int SpeciesId,
    int Level,
    string Type1,
    string? Type2,
    string Status,
    int Hp,
    int MaxHp,
    int XpThisLevel,
    int XpToNextLevel,
    int Experience,
    int BaseStatTotal,
    IReadOnlyList<StatRow> Stats,
    IReadOnlyList<MoveRow> Moves,
    // Null for a foe, which has no trainer of ours.
    RunTrainer? Trainer,
    // Dev Mode only: set by the enemy endpoint, null on every player overview.
    IReadOnlyList<StageRow>? Stages = null
)
{
    /// <summary>A party member's sheet: its own identity and moves, with live HP and status.</summary>
    public static PlayerOverviewDto From(Creature c, OverviewContext context) =>
        Of(c, CreatureSheet.Party(c), context);

    /// <summary>The Dev Mode foe sheet: the creature as it is fighting.</summary>
    public static PlayerOverviewDto FromLive(Creature c, OverviewContext context) =>
        Of(c, CreatureSheet.Live(c), context);

    private static PlayerOverviewDto Of(Creature c, CreatureSheet sheet, OverviewContext context)
    {
        var a = c.Attributes;
        var all = StatRanks.AmongSpecies(c, context.Species);
        var own = StatRanks.WithinSpecies(c);
        var stats = new List<StatRow>
        {
            new("HP", a.MaxHP, c.DvHP, c.ExpHP, all.Hp, own.Hp),
            new("ATK", sheet.Attack, c.DvAttack, c.ExpAttack, all.Attack, own.Attack),
            new("DEF", sheet.Defense, c.DvDefense, c.ExpDefense, all.Defense, own.Defense),
            new("SPC", sheet.Special, c.DvSpecial, c.ExpSpecial, all.Special, own.Special),
            new("SPD", sheet.Speed, c.DvSpeed, c.ExpSpeed, all.Speed, own.Speed),
        };
        var moves = sheet.Moves.Select(m => MoveRow.From(m.Move, m.Pp)).ToList();
        return new PlayerOverviewDto(
            c.Name,
            c.SpeciesName,
            sheet.SpeciesId,
            c.Level,
            (sheet.Type1 ?? DamageType.Normal).ToString(),
            sheet.Type2?.ToString(),
            c.Battle.Status.ToString(),
            a.HP,
            a.MaxHP,
            c.XpThisLevel,
            c.XpToNextLevel,
            c.Experience,
            c.BaseHP + c.BaseAttack + c.BaseDefense + c.BaseSpecial + sheet.BaseSpeed,
            stats,
            moves,
            context.Trainer
        );
    }
}

/// <summary>One Gen 1 stat (HP/ATK/DEF/SPC/SPD): the actual computed value plus its DV (0–15), Stat-Exp and ranks (0–100, <see cref="StatRanks"/>).</summary>
public sealed record StatRow(
    string Label,
    int Value,
    int Dv,
    int StatExp,
    int Rank,
    int SpeciesRank
);

/// <summary>One battle stat stage (−6 to +6) that isn't zero.</summary>
public sealed record StageRow(string Stat, int Stage)
{
    public static IReadOnlyList<StageRow> NonZeroOf(StatStages stages) =>
        Enum.GetValues<StageStat>()
            .Select(s => new StageRow(s.ToString(), stages.Of(s)))
            .Where(r => r.Stage != 0)
            .ToList();
}

/// <summary>One moveset entry, flattened for display.</summary>
public sealed record MoveRow(
    string Name,
    string Type,
    string Category,
    int Power,
    int Accuracy,
    int PpCurrent,
    int PpMax,
    string? Description
)
{
    public static MoveRow From(Attack a, int ppCurrent)
    {
        // Same "is this move damaging" test as LearnsetMoveSelector: positive base power, or a non-standard
        // damage formula (fixed-damage, level-based, OHKO, etc.). Damaging moves show their Gen 1 physical/
        // special class (by type); everything else is a Status move.
        bool damaging = a.BaseDamage > 0 || a.DamageCategory != DamageCategory.Standard;
        return new MoveRow(
            a.Name ?? "",
            a.DamageType.ToString(),
            damaging ? a.AttackType.ToString() : "Status",
            a.BaseDamage,
            a.Accuracy,
            ppCurrent,
            a.PowerPointsMax,
            a.Description
        );
    }
}
