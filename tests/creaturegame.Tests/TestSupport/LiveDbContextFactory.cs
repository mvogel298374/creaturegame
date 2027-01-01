using Microsoft.EntityFrameworkCore;

namespace creaturegame.Tests.TestSupport;

/// <summary>
/// Test factory over the live SQLite DBs — mirrors the production composition (parameterless context ctors
/// resolve them).
/// </summary>
internal sealed class LiveDbContextFactory<TContext>(Func<TContext> create)
    : IDbContextFactory<TContext>
    where TContext : DbContext
{
    public TContext CreateDbContext() => create();
}
