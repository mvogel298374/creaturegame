using creaturegame.DB;
using creaturegame.Generations;
using creaturegame.Web.Battle;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace creaturegame.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SpeciesController(IDbContextFactory<PokemonDbContext> pokemonFactory) : ControllerBase
{
    /// <summary>The dex Sandbox's starter picker offers: the generation's species scope (GENERATION_PROFILE.md §6).</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? generation = null)
    {
        // see docs/DEV_STANDARDS.md → Error Handling
        try
        {
            var profile = GameSessionManager.ProfileFor(GameController.ParseGeneration(generation));
            return Ok(await DexForAsync(profile));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[SpeciesController] GetAll failed: {ex}");
            return StatusCode(500, new { error = "Failed to load species" });
        }
    }

    /// <summary>The generation's professor starters, in table order, and their level.</summary>
    [HttpGet("starters")]
    public async Task<IActionResult> GetStarters([FromQuery] string? generation = null)
    {
        try
        {
            var profile = GameSessionManager.ProfileFor(GameController.ParseGeneration(generation));
            return Ok(await StartersForAsync(profile));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[SpeciesController] GetStarters failed: {ex}");
            return StatusCode(500, new { error = "Failed to load starters" });
        }
    }

    internal async Task<StartersDto> StartersForAsync(GenerationProfile profile)
    {
        var dex = (await DexForAsync(profile)).ToDictionary(s => s.Id);
        return new StartersDto(
            profile.Starters.Level,
            profile.Starters.SpeciesIds.Select(id => dex[id]).ToList()
        );
    }

    /// <summary>
    /// The picker's dex under <paramref name="profile"/>: its content scope over the species table, in id order.
    /// <c>internal</c> so the falsification probe drives the real query against a second profile — under Gen 1
    /// the scope is an identity, so only an alternate scope can observe that this read asks it at all
    /// (<c>docs/GENERATION_PROFILE.md</c> §4.2).
    /// </summary>
    internal async Task<IReadOnlyList<SpeciesSummaryDto>> DexForAsync(GenerationProfile profile)
    {
        await using var ctx = await pokemonFactory.CreateDbContextAsync();
        var all = await profile
            .ContentScope.Species(ctx.Species.AsNoTracking())
            .OrderBy(s => s.Id)
            .ToListAsync();
        return all.Select(SpeciesSummaryDto.From).ToList();
    }
}

/// <summary>The professor's offer on the wire.</summary>
public sealed record StartersDto(int Level, IReadOnlyList<SpeciesSummaryDto> Species);

/// <summary>
/// The starter picker's per-species card data. Serialises to the same camelCase JSON shape the endpoint has
/// always returned (previously an anonymous object; a named type so the scoped-dex probe can read it back).
/// </summary>
public sealed record SpeciesSummaryDto(
    int Id,
    string Name,
    string Type1,
    string? Type2,
    int BaseHp,
    int BaseAttack,
    int BaseDefense,
    int BaseSpecial,
    int BaseSpeed,
    int BaseStatTotal
)
{
    public static SpeciesSummaryDto From(PokemonSpecies s) =>
        new(
            s.Id,
            s.Name,
            s.Type1.ToString(),
            s.Type2?.ToString(),
            s.BaseHP,
            s.BaseAttack,
            s.BaseDefense,
            s.BaseSpecial,
            s.BaseSpeed,
            s.BaseHP + s.BaseAttack + s.BaseDefense + s.BaseSpecial + s.BaseSpeed
        );
}
