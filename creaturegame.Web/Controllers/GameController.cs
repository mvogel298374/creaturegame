using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Generations;
using creaturegame.Web.Battle;
using Microsoft.AspNetCore.Mvc;

namespace creaturegame.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GameController(GameSessionManager sessionManager, EncounterFactory encounters)
    : ControllerBase
{
    [HttpPost("start")]
    public async Task<IActionResult> Start([FromBody] StartGameRequest req)
    {
        try
        {
            if (GameModes.Parse(req.Mode) is not { } mode)
                return BadRequest(new { error = "Unknown game mode" });
            var modeRules = GameModes.For(mode);

            var difficulty = ParseDifficulty(req.Difficulty);
            if (!modeRules.Difficulties.Contains(difficulty))
                return BadRequest(new { error = $"{mode} is not played on {difficulty}" });

            var generation = ParseGeneration(req.Generation);
            var profile = GameSessionManager.ProfileFor(generation);
            if (
                modeRules.Starter.LevelFor(req.SpeciesId, req.Level, profile) is not { } playerLevel
            )
                return BadRequest(new { error = $"{mode} does not offer that starter" });

            // One seed per run — threads the whole run (ARCHITECTURE.md §2.10). Random.Shared here only
            // *chooses* a seed when the client didn't supply one; no run draw itself is unseeded.
            int seed = req.Seed ?? Random.Shared.Next();
            var rng = new SeededRandomSource(seed);

            // Resolved here because the STARTER is built before a session exists; GameSessionManager resolves
            // the same profile again from the stored Generation when the run is claimed.
            var setup = await encounters.CreatePlayerSetupAsync(
                req.SpeciesId,
                playerLevel,
                profile,
                rng
            );
            if (setup == null)
                return BadRequest(new { error = "Unknown species or empty move database" });

            // Applied before the session exists so BattleStarted.PlayerName already reflects it — no event
            // schema change needed (docs/TODO.md — Creature Naming). A blank/whitespace/missing nickname keeps
            // the species-derived default BuildCreature already gave setup.Player.
            setup.Player.Name = NicknameRules.Normalize(req.Nickname, setup.Player.Name);

            // The session holds the persistent player, the shared move pool, the run's bag + item catalog, and
            // the run's seeded RNG; each encounter's enemy is built by the run loop via the EncounterFactory
            // (so the chain can keep producing foes), all drawing from the same stream.
            var gameId = sessionManager.RegisterSession(
                setup.Player,
                setup.AllMoves,
                setup.Bag,
                setup.Wallet,
                setup.AllItems,
                rng,
                setup.PlayableBiomes,
                difficulty,
                generation,
                mode,
                setup.MachineMovesBySpecies,
                setup.Evolutions,
                new OverviewContext(
                    RunTrainer.For(profile, seed, req.PlayerName),
                    setup.AllSpecies
                ),
                modeRules.Route.RoutesFor(profile, rng),
                // The manager honours these only under Dev Mode.
                forceDraft: req.ForceDraft == true,
                startWithMasterBall: req.MasterBall == true,
                forceStone: req.ForceStone == true
            );
            Console.WriteLine(
                $"[GameController] Started run {gameId} with seed {seed}, mode {mode}, difficulty {difficulty}, generation {generation}."
            );
            return Ok(new { gameId, seed });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[GameController] Start failed: {ex}");
            return StatusCode(500, new { error = "Failed to start game" });
        }
    }

    /// <summary>The default player name and maximum length the start screens show.</summary>
    [HttpGet("player-naming")]
    public IActionResult GetPlayerNaming([FromQuery] string? generation = null) =>
        Ok(GameSessionManager.ProfileFor(ParseGeneration(generation)).PlayerNaming);

    /// <summary>A missing or misspelled difficulty is Normal (ARCHITECTURE.md §2.14).</summary>
    internal static Difficulty ParseDifficulty(string? value) =>
        Enum.TryParse<Difficulty>(value, ignoreCase: true, out var parsed)
            ? parsed
            : Difficulty.Normal;

    /// <summary>A missing, unrecognised or unregistered generation is Gen 1 (GENERATION_PROFILE.md §6).</summary>
    internal static Generation ParseGeneration(string? value) =>
        Enum.TryParse<Generation>(value, ignoreCase: true, out var parsed)
        && GenerationProfiles.Registered.Contains(parsed)
            ? parsed
            : Generation.One;

    /// <summary>
    /// On-demand snapshot of the run's live player creature for the in-battle overview (CHECK POKEMON):
    /// actual stats, DVs, Stat-Exp, XP, and full move data. Reads the in-session <see cref="creaturegame.Creatures.Creature"/>.
    /// </summary>
    [HttpGet("{gameId}/player")]
    public IActionResult GetPlayer(string gameId)
    {
        var player = sessionManager.GetPlayerCreature(gameId);
        if (player is null || sessionManager.GetOverviewContext(gameId) is not { } context)
            return NotFound(new { error = "No active game with that id" });
        return Ok(PlayerOverviewDto.From(player, context));
    }

    /// <summary>
    /// Same as <see cref="GetPlayer"/> but for an arbitrary party slot — the CHECK POKEMON party-member picker
    /// (docs/TODO.md). Fainted/benched members included; 404 on an unknown game or an out-of-range slot.
    /// </summary>
    [HttpGet("{gameId}/player/{slot:int}")]
    public IActionResult GetPlayerSlot(string gameId, int slot)
    {
        var player = sessionManager.GetPlayerCreature(gameId, slot);
        if (player is null || sessionManager.GetOverviewContext(gameId) is not { } context)
            return NotFound(new { error = "No active game with that id, or invalid party slot" });
        return Ok(PlayerOverviewDto.From(player, context));
    }

    /// <summary>
    /// The run's current bag contents (held quantity joined with item data) for the in-battle bag menu.
    /// Reads the live session bag; 404 if the game is unknown or not yet started.
    /// </summary>
    [HttpGet("{gameId}/bag")]
    public IActionResult GetBag(string gameId)
    {
        var bag = sessionManager.GetBagContents(gameId);
        if (bag is null)
            return NotFound(new { error = "No active game with that id" });
        return Ok(bag);
    }

    /// <summary>The run's current gold balance for the HUD. 404 if the game is unknown or not yet started —
    /// parity with <see cref="GetBag"/>.</summary>
    [HttpGet("{gameId}/gold")]
    public IActionResult GetGold(string gameId)
    {
        var gold = sessionManager.GetWallet(gameId);
        if (gold is null)
            return NotFound(new { error = "No active game with that id" });
        return Ok(new { gold });
    }

    /// <summary>The run's current party roster for the roster panel to hydrate on load / after a reconnect
    /// (events don't replay across a disconnect gap). Same wire shape as the pushed <c>PartyUpdated</c> event.
    /// 404 if the game is unknown — parity with <see cref="GetBag"/> / <see cref="GetGold"/>.</summary>
    [HttpGet("{gameId}/party")]
    public IActionResult GetParty(string gameId)
    {
        var party = sessionManager.GetParty(gameId);
        if (party is null)
            return NotFound(new { error = "No active game with that id" });
        return Ok(party);
    }
}

public record StartGameRequest(
    int SpeciesId,
    int? Level = null,
    int? Seed = null,
    string? Difficulty = null,
    string? Generation = null,
    string? Nickname = null,
    bool? ForceDraft = null,
    bool? MasterBall = null,
    bool? ForceStone = null,
    string? Mode = null,
    string? PlayerName = null
);
