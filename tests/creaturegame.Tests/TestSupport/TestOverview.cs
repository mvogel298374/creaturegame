using creaturegame.DB;
using creaturegame.Generations;
using creaturegame.Web.Battle;

namespace creaturegame.Tests.TestSupport;

internal static class TestOverview
{
    public static readonly OverviewContext Context = new(new RunTrainer("TESTER", 12345), []);

    public static PokemonSpecies Species(int id, int allStats) =>
        new()
        {
            Id = id,
            BaseHP = allStats,
            BaseAttack = allStats,
            BaseDefense = allStats,
            BaseSpecial = allStats,
            BaseSpeed = allStats,
        };
}
