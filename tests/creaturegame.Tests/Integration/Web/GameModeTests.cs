using System.Text.Json;
using creaturegame.DB;
using creaturegame.Generations;
using creaturegame.Tests.TestSupport;
using creaturegame.Web.Battle;
using creaturegame.Web.Controllers;
using Microsoft.AspNetCore.Mvc;

namespace creaturegame.Tests.Integration.Web;

/// <summary>What each game mode accepts at run start (<c>ARCHITECTURE.md</c> §2.14).</summary>
public class GameModeTests
{
    private const int Bulbasaur = 1;
    private const int Charmander = 4;
    private const int Squirtle = 7;
    private const int Mewtwo = 150;

    private static (GameController Controller, GameSessionManager Manager) Build()
    {
        var factory = new EncounterFactory(
            new LiveDbContextFactory<PokemonDbContext>(() => new PokemonDbContext()),
            new LiveDbContextFactory<MovesDbContext>(() => new MovesDbContext()),
            new LiveDbContextFactory<ItemsDbContext>(() => new ItemsDbContext())
        );
        var manager = new GameSessionManager(hubContext: null!, factory);
        return (new GameController(manager, factory), manager);
    }

    private static async Task<PendingSession> StartAsync(StartGameRequest request)
    {
        var (controller, manager) = Build();
        var ok = Assert.IsType<OkObjectResult>(await controller.Start(request));
        using var body = JsonDocument.Parse(JsonSerializer.Serialize(ok.Value));
        return manager.PendingSessionFor(body.RootElement.GetProperty("gameId").GetString()!)!;
    }

    private static async Task AssertRefusedAsync(StartGameRequest request) =>
        Assert.IsType<BadRequestObjectResult>(await Build().Controller.Start(request));

    [Theory]
    [InlineData(Charmander)]
    [InlineData(Squirtle)]
    [InlineData(Bulbasaur)]
    public async Task Story_GivesAProfessorStarterAtLevelFive_WithoutBeingToldTheLevel(int species)
    {
        var session = await StartAsync(new StartGameRequest(species, Mode: "Story"));

        Assert.Equal(species, session.Player.SpeciesId);
        Assert.Equal(5, session.Player.Level);
        Assert.Equal(GameMode.Story, session.Mode);
        Assert.Equal(Difficulty.Normal, session.Difficulty);
    }

    [Fact]
    public Task Story_RefusesASpeciesTheProfessorDoesNotOffer() =>
        AssertRefusedAsync(new StartGameRequest(Mewtwo, Mode: "Story"));

    [Theory]
    [InlineData(4)]
    [InlineData(6)]
    [InlineData(50)]
    public Task Story_RefusesAnyOtherLevel_RatherThanClampingIt(int level) =>
        AssertRefusedAsync(new StartGameRequest(Charmander, Level: level, Mode: "Story"));

    [Theory]
    [InlineData("Easy")]
    [InlineData("Hard")]
    public Task Story_RefusesAnyDifficultyButNormal(string difficulty) =>
        AssertRefusedAsync(new StartGameRequest(Charmander, Difficulty: difficulty, Mode: "Story"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("bogus")]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("7")]
    public Task AMissingOrUnknownMode_IsRefused_NotDefaulted(string? mode) =>
        AssertRefusedAsync(new StartGameRequest(Charmander, Level: 5, Mode: mode));

    [Theory]
    [InlineData(null, 50)]
    [InlineData(1, 5)]
    [InlineData(37, 37)]
    [InlineData(500, 100)]
    public async Task Sandbox_TakesAnySpecies_AndClampsTheLevel(int? requested, int expected)
    {
        var session = await StartAsync(
            new StartGameRequest(Mewtwo, Level: requested, Difficulty: "Hard", Mode: "sandbox")
        );

        Assert.Equal(Mewtwo, session.Player.SpeciesId);
        Assert.Equal(expected, session.Player.Level);
        Assert.Equal(GameMode.Sandbox, session.Mode);
        Assert.Equal(Difficulty.Hard, session.Difficulty);
    }

    [Fact]
    public void Story_TakesItsStartersAndLevelOffTheProfile()
    {
        var rule = GameModes.For(GameMode.Story).Starter;
        var alt = TestAltProfile.Instance;
        int altStarter = alt.Starters.SpeciesIds[0];

        Assert.Equal(alt.Starters.Level, rule.LevelFor(altStarter, null, alt));
        Assert.Null(rule.LevelFor(altStarter, Gen1Profile.Instance.Starters.Level, alt));
        Assert.Null(rule.LevelFor(Charmander, null, alt));
        Assert.Null(rule.LevelFor(altStarter, null, Gen1Profile.Instance));
    }

    [Fact]
    public void EveryMode_HasADefinition() =>
        Assert.All(
            Enum.GetValues<GameMode>(),
            mode => Assert.NotEmpty(GameModes.For(mode).Difficulties)
        );
}
