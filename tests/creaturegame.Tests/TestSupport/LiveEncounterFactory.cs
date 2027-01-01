using creaturegame.DB;
using creaturegame.Web.Battle;

namespace creaturegame.Tests.TestSupport;

/// <summary>An <see cref="EncounterFactory"/> over the live SQLite databases, which must be populated.</summary>
internal static class LiveEncounterFactory
{
    public static EncounterFactory Create() =>
        new(
            new LiveDbContextFactory<PokemonDbContext>(() => new PokemonDbContext()),
            new LiveDbContextFactory<MovesDbContext>(() => new MovesDbContext()),
            new LiveDbContextFactory<ItemsDbContext>(() => new ItemsDbContext())
        );
}
